# COMBAT FORMULAS SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** This document + `06A_Combat_Calculation_Specification.md` are authoritative
> for combat math. Values marked **[D-##]** come from `00_Index_and_Decision_Log.md`.
> This spec supersedes conflicting statements in `01` §5.5, `02` §4.2, `04` §3.1, `06A` §2.4,
> `06B` and `07` §4.3 where noted.

---

## TABLE OF CONTENTS

1. [Modifier System](#1-modifier-system)
2. [Damage Calculation Pipeline](#2-damage-calculation-pipeline)
3. [Hit, Dodge & Block](#3-hit-dodge--block)
4. [Critical Strikes](#4-critical-strikes)
5. [Resistance & Penetration](#5-resistance--penetration)
6. [Damage over Time](#6-damage-over-time)
7. [EHP & Defensive Layers](#7-ehp--defensive-layers)
8. [Trigger / Proc Engine](#8-trigger--proc-engine)
9. [Reference Implementation](#9-reference-implementation)
10. [Test Cases](#10-test-cases)

---

## 1. MODIFIER SYSTEM

### 1.1 Modifier Modes **[D-C03]**

Every modifier has a **type** (what stat it touches) and a **mode** (how it combines).
The `increased` / `reduced` booleans in `05` are replaced by a single `mode` field:

| Mode | Combine rule | Example text |
|------|--------------|--------------|
| `Added` | flat value added to base | "+20 Fire Damage" |
| `Increased` | **additive group**: all applicable sources sum, then `× (1 + Σ)` | "50% increased Fire Damage" |
| `Reduced` | **additive group**: subtracts, then `× (1 + Σ)` | "10% reduced Cooldown" |
| `More` | **multiplicative**: each source multiplies individually `× (1 + v)` | "20% more Damage" |
| `Less` | **multiplicative**: each source multiplies individually `× (1 − v)` | "10% less Cooldown" |

**Grouping rule:** an `Increased`/`Reduced` modifier applies to a stat if its *category*
matches — a generic "increased Damage" and a specific "increased Fire Damage" both apply to
fire damage and **sum into the same additive group**. `More`/`Less` modifiers never merge:
each one is a separate multiplication.

### 1.2 Modifier Data (replaces `05` ModifierData)

```json
{
  "id": "MOD_SUP002_001",
  "type": "DamageMultiplier",
  "mode": "Increased",
  "value": 0.5,
  "priority": 0,
  "appliesTo": "Fire",
  "description": "50% increased Fire Damage"
}
```

**Unified `type` enum** (must match in `05` §4/§5/§8, `02` §4.3, `03` §4.1, `04` §3.1):

```
DamageMultiplier, DamageAdded, DamageConversion,
DamageOverTime, DamageOverTimeMultiplier,
CriticalChance, CriticalMultiplier, AttackSpeed, SpellSpeed,
Health, Mana, EnergyShield, Strength, Dexterity, Intelligence,
ResourceCost, CooldownReduction,
PhysicalResistance, FireResistance, ColdResistance,
LightningResistance, AcidResistance, ChaosResistance, AllElementalResistance,
ResistancePenetration, Evasion, Accuracy, BlockChance, BlockEffectiveness
```

> `AllElementalResistance` expands equally across `PhysicalResistance` through `ChaosResistance` at aggregation time (supports `SUP012`, `MM02`, `MPD03`, **`[X46]`**). Element-specific resistance types (`FireResistance`, …) exist so that `05` §5.2's example passes its own schema **[X05]**.
> `DamageOverTime` = additive "increased DoT" group (D-C20); `DamageOverTimeMultiplier`
> = the multiplicative DoT multiplier group (D-C19).

### 1.3 Application order within a stat

```
1. Start with base value (from base type / character / skill)
2. Add all `Added` modifiers        → flat sum
3. Sum all applicable Increased − Reduced   → one factor: (1 + ΣInc − ΣRed)
4. Multiply each More/Less individually    → Π(1 + Moreᵢ) × Π(1 − Lessᵢ)
5. Clamp to the stat's own min/max (where one exists)
```

`priority` only resolves *ordering conflicts for mutually exclusive modifiers* (e.g. two
"best-of" rules); it never changes arithmetic grouping.

---

## 2. DAMAGE CALCULATION PIPELINE

### 2.1 Order **[D-C01]**

```
 1. Base Damage
 2. Apply More/Less            (each multiplies independently)
 3. Apply Increased/Reduced    (one summed factor)
 4. Apply Damage Conversion    (preserves total, per D-C16)
 5. Calculate Resistance       (defender, clamped per target kind, D-C07)
 6. Apply Penetration          (D-C09)
 7. Apply Critical Multiplier  (if crit — D-C04)
 8. Apply Damage Ailments      (ignite / freeze / shock application)
 9. Apply other flat additive modifiers
```

Steps 2 and 3 are commutative (both are multiplication) — the listed order is canonical for
code and tests so results are bit-identical everywhere.

### 2.2 Formula **[D-C02]**

```
Damage = Base
       × Π (1 + Moreᵢ)
       × (1 + ΣIncreased − ΣReduced)
       × Conversion
       × 100 / (100 + EffectiveResistance)
       × CritMultiplier          // 2.0 or 1.0
```

**Vulnerable is NOT in the vertical slice [D-C17].** No step applies it.

### 2.3 Conversion **[D-C16]**

- Conversion **preserves total damage**: `Σ(after) = Π(before)`.
  100 Physical with 50 %→Fire and 50 %→Cold becomes **0 Physical + 50 Fire + 50 Cold**, never 150.
- Conversion is applied *before* resistance; each resulting portion is then resisted separately
  with that portion's own resistance and penetration.
- Conversion sources may not exceed 100 % total per damage type; excess is clamped.

---

## 3. HIT, DODGE & BLOCK

> Previously referenced by `01` §4.3, `10` §3.2 and `06A` §5.1 but never defined.

### 3.1 Hit chance — attack skills only **[D-C14]**

```
Hit% = clamp( Accuracy / (Accuracy + Evasion) × 100 , 5 , 100 )
```

| Stat | Base | Growth |
|------|------|--------|
| Accuracy | 100 | +5 per level, + gear, + passives |
| Evasion | 0 | + gear, + passives |

Examples: Acc 100 vs Eva 0 → **100 %** · Acc 100 vs Eva 100 → **50 %** · Acc 200 vs Eva 100 → **66.7 %**

- **Spells always hit.** Evasion is attack-only (PoE-style). This makes "Hit Accuracy 100 %"
  in `10` §3.2 verifiable for spells and formula-driven for attacks.
- A miss from Evasion is reported as a *dodge* in the `HitResult` (`HitConfirmed = false`).
- Hit is rolled **before** damage calculation; a missed hit performs no damage, no ailments,
  and fires no `OnHit` triggers.

### 3.2 Block **[D-C15]**

Rolled **after** a successful hit, only if the defender has `BlockChance > 0`:

```
BlockChance  = clamp(BlockChance, 0, 75)%
EffectiveBlock% = BlockChance
On block:  DamageTaken × (1 − BlockEffectiveness)
          BlockEffectiveness = clamp(BlockEffectiveness, 0, 75)%
```

- Block applies to attack hits **and** spell hits (it is a shield/stance reaction).
- A blocked hit still counts as a hit: `OnHit` triggers fire, `HitResult.IsBlocked = true`.
- Block does not interact with critical rolls (crit is decided first, block reduces the result).

### 3.3 HitResult additions

```csharp
public class HitResult
{
    public DamageType Type;
    public float BaseDamage;
    public float FinalDamage;
    public bool  HitConfirmed;      // false = missed (evasion)
    public bool  IsBlocked;         // true = block rolled
    public bool  IsCritical;
    public float CriticalMultiplier;
    public float HitChance;
    public float BlockChanceRolled;
    public List<StatusEffect> AppliedEffects;
}
```

---

## 4. CRITICAL STRIKES

### 4.1 Multiplier **[D-C04]**

**200 % (2.0×)** for players and monsters alike.

### 4.2 Crit chance **[D-C05]**

```
CritChance = (Base + Additional) × (1 + ΣIncreased) × Π(1 + More)
clamp to [0, 100]%
```

### 4.3 Crit avoidance **[D-C06]** (adopted from Last Epoch)

```
EffectiveCritChance = CritChance × (1 − CritAvoidance)
CritAvoidance clamped to [0, 100]%
```

Example: 20 % crit chance, 30 % avoidance → 14 % effective.

### 4.4 Roll order

1. Hit roll (attacks only) → miss ends the hit.
2. Crit roll on `EffectiveCritChance`.
3. Block roll.
4. Damage pipeline (crit multiplier at step 7).

Luck and bifurcated critical strikes are **deferred past the slice** (`R1` §7.1 conflicts with
`R1` §6.1 — resolved: not adopted now **[X24]**).

### 4.5 Player Cast & Interrupt State `[D-T10]`

- Base player movement speed is **`4.0 m/s`** (`256 px/s` at `1 m = 64 px`).
- Entering `CHARGING` (`castTime > 0`) locks player movement for the cast windup.
- **Mana cost and Cooldown commit at the Cast Point** (`CHARGING → EXECUTING`).
- If Stun or Freeze interrupts `CHARGING`, the state returns to `INTERRUPTED → READY` (`IDLE`) with **zero Mana spent and zero Cooldown triggered** (`07` §6.2).

### 4.6 Resource Regeneration & Sustain `[D-C21]`

Because Life/Mana flasks are rejected (`00` §5), baseline sustain uses in-combat and out-of-combat regeneration:

| State | Trigger | Health Regen | Mana Regen | Energy Shield Recharge |
|-------|---------|--------------|------------|------------------------|
| **In-combat** | Any hit dealt or taken within last `4.0 s` | `0.5% MaxHealth / s` + flat gear/passive regen | `3.0% MaxMana / s` + flat gear/passive regen | Delayed (no base recharge in combat) |
| **Out-of-combat** | `≥ 4.0 s` elapsed since last hit dealt or taken | `6.0% MaxHealth / s` | `10.0% MaxMana / s` | `33.3% MaxES / s` after `2.0 s` without damage |

```
CombatState = (GameClock.Seconds - LastCombatActionAt) >= 4.0f ? OutOfCombat : InCombat
```

- Full recovery from `1 HP / 0 Mana / 0 ES` completes in `≤ 17.0 s` (`19` §4.3 target: `≤ 20 s`), and transitioning between areas restores `100%` Health, Mana, and Energy Shield.
- Regeneration ticks at `60 Hz` on the main combat loop (`TickRegen(1f / 60f)`).

---

## 5. RESISTANCE & PENETRATION

### 5.1 Formula **[D-C08]**

```
DamageTaken = Damage × 100 / (100 + Resistance%)
```

| Resistance | Damage taken |
|------------|--------------|
| −50 % | 150 % |
| −25 % | 133 % |
| 0 % | 100 % |
| +25 % | 80 % |
| +50 % | 67 % |
| +75 % (enemy max) | 57 % |

### 5.2 Caps **[D-C07]**

| Target | Minimum | Maximum |
|--------|---------|---------|
| Player | −50 % | **+50 %** |
| Enemy (incl. boss) | −50 % | **+75 %** |

Stacking: **sum all applicable sources first, then clamp** to the target kind's range.

```csharp
float ClampResistance(float value, bool isPlayer)
    => Math.Clamp(value, -50f, isPlayer ? 50f : 75f);
```

> Fixes **[X22]**: `06A` §3.2 clamped every defender to +75.

### 5.3 Penetration **[D-C09]**

| Damage type | Max penetration |
|-------------|-----------------|
| Physical | **50 %** |
| Fire, Cold, Lightning, Acid, Chaos | **75 %** |

```
EffRes = clamp(Resistance − Penetration, target's min, target's max)
```

Example: enemy Fire Res +75 %, Fire Pen 50 % → EffRes 25 % → damage taken 80 %.

---

## 6. DAMAGE OVER TIME

### 6.1 Tick rate **[D-C10]**

**60 ticks/sec** (16.67 ms), matching `combatTickRate`. Damage per tick = `DPS / 60`.

### 6.2 DoT damage formula **[D-C19, D-C20, X38]**

DoT does **not** re-run the hit pipeline (`11` §2) and must **never double-dip** hit-damage `%Increased` or defender resistance. It snapshots once at application using either a hit's **pre-modifier, pre-mitigation base damage** (`HitDamageBase`) or a skill's authored `baseDps`:

#### 6.2.1 Hit-Derived Ailment DoT (Ignite / Poison / Bleed / Burn)

```
AilmentBase = HitDamageBase × AilmentPercent(type)            // pre-modifier, pre-resistance base damage (no double-dip)

DoT DPS     = AilmentBase
            × Π(1 + Moreᵢ) × (1 + ΣIncreased − ΣReduced)     // applicable DoT / element group (applied ONCE)
            × (1 + ΣDamageOverTime)                           // additive DoT group [D-C20]
            × Π(1 + DamageOverTimeMultiplierᵢ)                // multiplicative DoT multiplier [D-C19]
            × 100 / (100 + EffectiveRes(target, dotType))     // resistance applies ONCE at snapshot
per tick    = DoT DPS / 60                                    // D-C10
```

#### 6.2.2 Base-DoT Skills (e.g., `SKL004 Poison Cloud`, `SKL008 Acid Spray`)

Skills with an authored `StatusEffectData.baseDps` (`18` §3.2) bypass `AilmentBase` and scale directly:

```
DoT DPS     = StatusEffectData.baseDps
            × Π(1 + More_DoT_i) × (1 + ΣInc_Element_or_DoT − ΣRed)
            × Π(1 + DamageOverTimeMultiplierᵢ)
            × 100 / (100 + EffectiveRes(target, dotType))
```

**Ailment percentages (hit → DoT base) — authoritative in `19` §2.5 [D-C19]:**

| Ailment | % of hit snapshot | DoT damage type |
|---------|-------------------|-----------------|
| Ignite | **30 %** | Fire |
| Poison | **25 %** | Chaos |
| Bleed | **40 %** | Physical |
| Burn | **20 %** | Fire |

**Grouping rules:**

- `DamageOverTime` ("X % increased Damage over Time") is a **single additive group**
  shared by all DoT types — generic only; it does not merge with per-type groups.
- `DamageOverTimeMultiplier` ("X % Fire Damage over Time Multiplier") is **per damage
  type** and **multiplicative group-style**: values of the same type sum into one factor
  `1 + Σ`, different types never mix. Clamp Σ to **[0, +100 %]**.
- Hit-damage modifiers (`DamageMultiplier` etc.) affect only `AilmentBase` through the
  snapshot — they are **not** re-read while the instance lives (D-C12).
- Poison/Bleed/Burn/Ignite each snapshot independently; CC statuses (Freeze/Shock/Stun/
  Slow) have no damage formula.

> Resolves gap **H1–H4**: DoT now has an explicit formula, an additive DoT group, a
> per-type DoT multiplier, and defined hit→ailment percentages.

### 6.3 Types

| Type | Duration | Stacking rule | Source damage |
|------|----------|---------------|---------------|
| Poison | 5 s | **independent instances** | Chaos |
| Bleed | 8 s | **independent instances** | Physical |
| Burn | 6 s | **independent instances** | Fire |
| Ignite | 5 s | **highest instance only** (re-apply refreshes it) | Fire |
| Freeze | 3 s | single, re-apply refreshes | — (CC) |
| Shock | instant / short | single, re-apply refreshes | — (CC) |
| Stun | 2 s | single, re-apply refreshes | — (CC) |
| Slow | 5 s | single, re-apply refreshes | — (CC) |

### 6.4 Independent stacking — the single definition **[D-C11]**

Replaces the three conflicting definitions in `01` §5.5, `06A` §2.4 and `06B` A.6:

1. **Every application creates a new instance** with its own duration and its own snapshotted damage.
2. **All live instances tick**; the target's total DoT DPS = **Σ of all instances**.
3. Durations are **independent** — they are never merged or extended by re-application.
4. Re-application therefore always increases damage, encouraging frequent application (LE-style).

```
Poison A: 50 DPS, 5 s      ┐
                           ├─► total 110 DPS; A expires at t=5 s, B at t=7 s
Poison B: 60 DPS, 7 s      ┘
```

**Ignite (highest-only):** a new ignite replaces the current one only if its DPS is higher;
otherwise it is ignored. A refresh from the *same* source always resets duration.

### 6.5 Snapshot & kill credit **[D-C12]**

- Values (damage, scaling stats) are **frozen at application**; later stat changes do not
  alter a live instance.
- **First DoT applied** (earliest live instance that is still ticking at death) gets kill
  credit and `OnKill` triggers.

### 6.6 Limits **[D-C13]**

`maxDoTPerTarget = 20`, `maxDoTsTotal = 100`. When a target is at its cap, the **newest
application on that target is rejected** (returns `false` from `ApplyDoT`) and a debug event
is logged. Global cap evicts the oldest instance across all targets.

### 6.7 Lifecycle rules

- DoT instances are owned by a `DoTManager` keyed by `(targetId, instanceId)`.
- Cleanup runs every tick using the **game clock [D-T03]** — never `DateTime.UtcNow` **[X16]**.
- Expired instances are collected into a reusable `_toRemove` list (no LINQ in the tick path).

---

## 7. EHP & DEFENSIVE LAYERS

### 7.1 Formulas **[D-T06]**

```
EHP (untyped)  = Health + EnergyShield
EHP vs type X  = (Health + EnergyShield) × (100 + EffectiveResistanceX) / 100
```

- Replaces `02` §4.2 `Health × (1 + EnergyShield × 0.5)` and `04` §3.1
  `Health × (1 + Mana × 0.5)` — both wrong **[X02]**.
- Mana is a *resource*, never part of EHP.

### 7.2 Defensive layer order (incoming damage)

```
1. Hit roll (attacks only)     → miss: no damage
2. Block roll                  → ×(1 − BlockEffectiveness)
3. Resistance (per damage type)→ ×100/(100+EffRes)
4. Apply to Health, then Energy Shield
```

**Energy Shield** is a defensive buffer that absorbs damage after Health would be reduced —
for the slice, damage is applied to `Health + EnergyShield` as a single pool with no recharge
mechanic. Recharge, "stun on ES break", and low-ES penalties are **deferred post-slice**.

### 7.3 Energy vs Energy Shield **[D-P08]**

| | Energy | Energy Shield |
|---|--------|---------------|
| Role | **Offensive** resource | **Defensive** buffer |
| Max | 100 (fixed, + gear/passives later) | contributes to EHP |
| Spent by | skills with `resourceType: "Energy"` | — |
| Gained by | triggers ("On Kill: +5 Energy") | — |
| In slice | fully implemented | stat exists, no recharge content |

---

## 8. TRIGGER / PROC ENGINE

Fills the runtime half of gap **A7**; JSON schema lives in `18` §3.

### 8.1 Trigger types

`OnHit`, `OnCritical`, `OnKill`, `OnDamageTaken`, `OnStart`, `OnEnd`.

### 8.2 Ordering per damage event

```
1. OnHit            (only if HitConfirmed)
2. OnCritical       (only if IsCritical)
3. OnKill           (only if victim died — credited per D-C12)
4. OnDamageTaken    (on the defender side)
```

Handlers of the same trigger type run in ascending `priority`. Handlers registered by an
effect **created during this event** are queued and run after the current pass (no re-entrant
mutation of the handler list).

### 8.3 Loop guards **[D-C18]**

| Guard | Value | Behavior on breach |
|-------|-------|--------------------|
| Event budget | **1000 per tick** — counter resets at the start of every tick | further events are dropped + warning logged (never an exception mid-frame) |
| Max recursion depth | **10** | deeper events dropped + warning |
| Self-trigger | effects with duration < 0.1 s cannot trigger themselves | event silently dropped |

> Fixes **[X18]**: `02` §4.6 incremented `_eventBudget` forever without resetting, so the
> budget would be exhausted after 1000 events *in the whole game*, not per tick.

### 8.4 Determinism

- The engine is **synchronous [D-T02]**: `Execute(...)` returns `SkillResult`, no `Task`.
- The engine runs on the **main thread [D-T01]**; no locks, no queues between threads.
- All time comes from the accumulated **game clock [D-T03]**.
- RNG is a seeded `Xoshiro256++` owned by the combat core; the seed is part of the save
  (see `13`) so simulations and replays are reproducible.

---

## 9. REFERENCE IMPLEMENTATION

```csharp
public HitResult CalculateHit(ICombatant attacker, ICombatant defender, DamageType type,
                              float baseDamage, bool isSpell)
{
    // 1. Hit roll (attacks only; spells always hit)
    float hitChance = isSpell ? 100f
        : Clamp(attacker.Accuracy / (attacker.Accuracy + defender.Evasion) * 100f, 5f, 100f);
    bool hit = isSpell || Roll() * 100f < hitChance;
    if (!hit)
        return new HitResult { HitConfirmed = false, HitChance = hitChance };

    // 2. Base damage (saved pre-modifier for ailment snapshot, D-C19 [X38])
    float preModifierBase = baseDamage;
    float damage = baseDamage;

    // 3. More/Less — each multiplies individually
    foreach (var m in attacker.Stats.Where(s => s.Mode is ModifierMode.More or ModifierMode.Less))
        damage *= m.Mode == ModifierMode.More ? 1f + m.Value : 1f - m.Value;

    // 4. Increased/Reduced — one summed factor (generic + element-specific both count)
    float inc = attacker.Stats
        .Where(s => (s.Mode is ModifierMode.Increased or ModifierMode.Reduced)
                 && s.AppliesTo(type))
        .Sum(s => s.Mode == ModifierMode.Increased ? s.Value : -s.Value);
    damage *= MathF.Max(0f, 1f + inc);

    // 5. Conversion — distributes damage across up to 6 DamageType channels while preserving total (D-C16 [X39])
    Span<float> channels = stackalloc float[6];
    channels[(int)type] = damage;
    ApplyConversion(channels, attacker);

    // 6-7. Resistance and penetration per channel, clamped per target kind
    float capMax = defender.IsPlayer ? 50f : 75f;
    float totalPostResist = 0f;
    DamageType primaryType = type;
    float highestChannel = -1f;

    for (int i = 0; i < 6; i++)
    {
        float portion = channels[i];
        if (portion <= 0f) continue;

        var chType = (DamageType)i;
        float res    = Clamp(defender.GetResistance(chType), -50f, capMax);
        float pen    = Clamp(attacker.GetPenetration(chType), 0f,
                             chType == DamageType.Physical ? 50f : 75f);
        float effRes = Clamp(res - pen, -50f, capMax);
        float mitigated = portion * (100f / (100f + effRes));
        totalPostResist += mitigated;

        if (mitigated > highestChannel)
        {
            highestChannel = mitigated;
            primaryType = chType;
        }
    }

    damage = totalPostResist;

    // 8. Crit BEFORE Block (canonical RNG order per §3.2 & §4.4 [X40])
    bool crit = Roll() * 100f <
                Clamp(attacker.CritChance * (1f - Clamp(defender.CritAvoidance, 0f, 1f)), 0f, 100f);
    if (crit) damage *= attacker.CriticalMultiplier;   // 2.0 base [D-C04]

    // 9. Block (rolled after Hit & Crit)
    float blockChance = Clamp(defender.BlockChance, 0f, 75f);
    bool  blocked = Roll() * 100f < blockChance;
    if (blocked) damage *= 1f - Clamp(defender.BlockEffectiveness, 0f, 75f);

    return new HitResult
    {
        HitConfirmed = true, IsBlocked = blocked, IsCritical = crit,
        HitChance = hitChance, BaseDamage = preModifierBase,
        FinalDamage = damage, Type = primaryType
    };
}
```

---

## 10. TEST CASES

| # | Case | Expected |
|---|------|----------|
| T1 | 100 base, +50 % increased Fire, +20 % generic increased | `100 × 1.70 = 170` (grouped, **not** ×1.2×1.5) |
| T2 | 100 base, 20 % more, 10 % less | `100 × 1.20 × 0.90 = 108` |
| T3 | 100 Physical, 50 %→Fire, 50 %→Cold | `0 Phys + 50 Fire + 50 Cold`, Σ = 100 |
| T4 | Enemy Fire Res +75, Fire Pen 50 | EffRes 25 → damage ×0.80 |
| T5 | Player Fire Res +80 (summed) | clamped to +50 → damage ×0.667 |
| T6 | Player Res +80 vs Enemy Res +80 | player takes ×0.667, enemy takes ×0.571 |
| T7 | Acc 100 vs Eva 100, attack | 50 % hit over 10 k rolls ±1 % |
| T8 | Spell vs Eva 1000 | always hits |
| T9 | Block 40 %, effect 50 %, 1 k blocked hits | mean damage ×0.50 |
| T10 | Crit 20 %, avoidance 30 % | effective crit 14 % ±1 % over 100 k rolls |
| T11 | Two poisons 50 + 60 DPS | live total 110 DPS; expires at 5 s and 7 s respectively |
| T12 | Ignite 60 applied over live ignite 50 | replaced (higher); applied over live 70 → rejected |
| T13 | DoT source gains +50 % damage after application | live instance unchanged (snapshot) |
| T14 | DoT kill | `OnKill` credited to earliest applied instance |
| T15 | 1001st event in one tick | dropped, warning logged, no exception |
| T16 | Event depth 11 | dropped, warning logged |
| T17 | EHP 1000 Health + 200 ES, Fire Res +50 | `EHP = 1200`, `EHP vs Fire = 1800` |
| T18 | Ignite 30 % of 100 hit, +50 % increased Fire, +20 % generic DoT, +30 % Fire DoT Multi | `base 30 × 1.5 × 1.2 × 1.3 = 70.2 DPS` (groups separate) |
| T19 | DoT Multi sources +60 % + +70 % Fire | Σ clamped to +100 % → ×2.0, not ×1.6×1.7 |
| T20 | DoT applied, then +100 % hit damage buff | live instance unchanged (snapshot, D-C12) |
| T21 | Burn 20 % vs Ignite 30 % same hit | both apply (different ailments), each own instance |
| T22 | Base-DoT skill (`baseDps: 40`), +50 % DoT, 25 % enemy Chaos Res | `40 × 1.5 × (100/125) = 48.0 DPS` (`D-C19`, X38) |
| T23 | RNG order check: 50 % Crit, 50 % Block | Crit roll always consumes PRNG state prior to Block roll (`§4.4`, X40) |
| T24 | Out-of-combat regen (`t = 4.0 s`) from 0% HP/Mana/ES | Reaches 100 % HP/Mana/ES in `≤ 17 s` (`D-C21`) |

---

*Document maintained by development team. Created: 2026-01-05. See `00_Index_and_Decision_Log.md` §2 for all [D-##] values.*
