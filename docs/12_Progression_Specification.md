# PROGRESSION SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** Values marked **[D-##]** come from `00_Index_and_Decision_Log.md`.
> This spec supersedes `01` §4.4/§7 (point totals were impossible at level 80) and
> `04` §2.4 (broken `PassivePointsAvailable++`).

---

## TABLE OF CONTENTS

1. [Level & Experience](#1-level--experience)
2. [Level-Up Rewards](#2-level-up-rewards)
3. [Attributes](#3-attributes)
4. [Passive Tree](#4-passive-tree)
5. [Specialization](#5-specialization)
6. [Respec](#6-respec)
7. [Implementation Notes](#7-implementation-notes)
8. [Test Cases](#8-test-cases)

---

## 1. LEVEL & EXPERIENCE

### 1.1 Basics **[D-P01]**

| Parameter | Value |
|-----------|-------|
| Maximum level (vertical slice) | **80** |
| Starting level | 1 |
| Experience source | monster kills (normal / elite / boss multipliers), area completion |
| Death penalty | none in the slice (flagged for post-slice design) |

### 1.2 Experience curve **[D-P07]**

```
NextLevelXP(L) = round(100 × L^1.8)
```

| Level → next | XP needed | Cumulative |
|--------------|-----------|------------|
| 1 → 2 | 100 | 100 |
| 10 → 11 | 6,310 | ~28,000 |
| 40 → 41 | 131,000 | ~2,400,000 |
| 79 → 80 | 268,000 | ~7,700,000 |

- This is a **placeholder tuned by the combat simulator** (`19`): the acceptance target is
  that reaching level 80 requires roughly **8–12 hours of the slice content** once monster
  XP values are authored. Adjust the exponent, never the shape (front-loaded early levels).
- XP is stored as `long` (cumulative total), not per-level remainder.

```csharp
public long ExperienceTotal { get; private set; }
public int  Level { get; private set; } = 1;

public long NextLevelXP(int level) => (long)Math.Round(100 * Math.Pow(level, 1.8));

public void GrantXP(long amount)
{
    ExperienceTotal += amount;
    while (Level < MaxLevel && ExperienceTotal >= CumulativeXPFor(Level + 1))
        ApplyLevelUp();
}
```

> Fixes **[X04]**: the sample in `04` only handled one level-up per call.

---

## 2. LEVEL-UP REWARDS **[D-P06]**

Each level-up grants:

| Reward | Amount | Notes |
|--------|--------|-------|
| Life | **+4** automatic | contributes to Health |
| Mana | **+2** automatic | contributes to MaxMana |
| Attribute points | **+3** player-distributed | see §3 |
| Passive point | only per the cadence in §4 | **no skill points** — see §4.4 |

**Skill points do not exist [D-P03].** Active and support skills are acquired as gem drops
(PoE-style). `01` §7.3 is deleted; nothing in the game consumes a "skill point".

---

## 3. ATTRIBUTES **[D-P05]**

### 3.1 Distribution

- **+3 points per level**, freely allocated among **Strength / Dexterity / Intelligence**.
- Levels 2–80 each grant 3 points → **237 points** available at level 80
  (level 1 grants none; points are granted *on* level-up).
- Allocation is part of the save file (`13`); unspent points are allowed and shown in UI.

### 3.2 Attribute effects

| Attribute | Primary effects (slice) |
|-----------|-------------------------|
| **Strength** | +2 flat Life per point, +0.5 % Physical damage per 10 points, gear/skill requirements |
| **Dexterity** | +1 Accuracy per point, +1 Evasion per point, +0.2 % critical chance per 10 points (capped +30 %), requirements |
| **Intelligence** | +2 flat Mana per point, +0.5 % Elemental damage per 10 points, +1 Energy Shield per 2 points, requirements |

Scaling constants are **balance targets** — per-point effects and share caps live in
`19` §4.4; the simulator tunes within them (never in this file).

### 3.3 Requirements gate

Gears and skills declare `requiredStrength/Dexterity/Intelligence`. Requirements are checked
on equip/cast only — **there are no class restrictions anywhere [D-I03]**; a wizard can
equip an axe if the attribute requirement is met.

### 3.4 Level 1 Starter Loadout & Movement Baseline `[D-T10, D-C21]`

- **Spawn location:** `AR04` (*Hearthfall* safe hub), Level 1, `100` Base Health, `50` Base Mana, `BaseMoveSpeed = 4.0 m/s` (`256 px/s`).
- **Starter items & gems (selected at character creation):**
  - *Caster starter:* Common T4 Wand (`BASE001`) + Active Skill Gem `SKL001` (*Fireball*).
  - *Weapon/Attack starter:* Common T4 Dagger (`BASE004`) + Active Skill Gem `SKL006` (*Arcane Lash*).
- **Gem Acquisition Rule (`D-P03`):** Skill and support gems drop via `LootTableData` (`18` §3.5) and unlock directly into the character's Skill Collection (`S` panel, never consuming the 40-slot equipment inventory).

---

## 4. PASSIVE TREE

### 4.1 Point budget **[D-P02]**

```
PassivePointsEarned(level) = ceil(level / 2)
```

| Level | 1 | 2 | 3 | 10 | 40 | 80 |
|-------|---|---|---|----|----|----|
| Earned | 1 | 1 | 2 | 5 | 20 | **40** |

- **40 points at cap**, matching the 40-node slice tree so the tree cannot be fully taken.
- This replaces `01` §7.1's impossible "120 points (level + 1)" **[X27]**.

```csharp
public int PassivePointsEarned  => (Level + 1) / 2;      // ceil(level/2)
public int PassivePointsSpent   { get; private set; }
public int PassivePointsAvailable => PassivePointsEarned - PassivePointsSpent;
```

> Fixes **[X03]**: `04` mutated a get-only property (`PassivePointsAvailable++`).

### 4.2 Node types (from `01` §7.1, clarified)

| Type | Rule |
|------|------|
| Standard | requires ≥1 adjacent taken node |
| Linked | requires its specific `prerequisiteNodeId` |
| **Alternative** | requires its prerequisite; taking it **locks its `alternativeNodes`** |
| Keystone | changes a rule; requires a nearby taken node; keystone cluster entered through exactly one gateway |

### 4.3 Slice tree requirements

- **40 nodes total**: 10 Attribute, 10 Combat, 10 DoT, 10 Utility (`08` A.3).
- Must contain **≥5 Alternative pairs** (mutually exclusive) — without exclusivity, 40 points
  for 40 nodes would allow taking everything and destroy build choice.
- All nodes are validated against `05` PassiveNodeData schema at content-load time.

### 4.4 No skill points **[D-P03]**

Skills come from gems. Passive nodes may *modify* skills (e.g. "Fireball has 20 % increased
area") but never *unlock* them.

### 4.5 Canonical 40-Node Passive Tree Catalog (`PNS001–PNS040`)

All 40 slice nodes validate against `05` §6.1 `PassiveNodeData.json` and use only the canonical
29-value `ModifierType` enum (`05` §8.1 / `11` §1.2). The graph contains **6 Alternative
mutually exclusive pairs** (`PNS015↔PNS016`, `PNS017↔PNS018`, `PNS025↔PNS026`,
`PNS027↔PNS028`, `PNS035↔PNS036`, `PNS037↔PNS038`, exceeding the `≥ 5` floor in `[D-P02]`)
and **4 Keystones** (`PNS020`, `PNS030`, `PNS039`, `PNS040`). Root gateways (`PNS001`,
`PNS004`, `PNS007`) carry `prerequisite: "None"`.

#### Branch A — Attribute Spine (`PNS001–PNS010`)

| ID | Name | Prerequisite (`type / prerequisiteNodeId`) | Alternative (`alternativeNodes`) | Modifier (`type / mode / appliesTo / value`) |
|----|------|------------------------------------------|----------------------------------|----------------------------------------------|
| `PNS001` | **Brawn Gateway** | `None` / — | — | `Strength / Added / Strength / 10` |
| `PNS002` | **Titan's Sinew** | `Linked` / `PNS001` | — | `Strength / Added / Strength / 15` |
| `PNS003` | **Iron-Bound Might** | `Linked` / `PNS002` | — | `Strength / Added / Strength / 20`, `Health / Added / Health / 20` |
| `PNS004` | **Agility Gateway** | `None` / — | — | `Dexterity / Added / Dexterity / 10` |
| `PNS005` | **Fleet Footwork** | `Linked` / `PNS004` | — | `Dexterity / Added / Dexterity / 15` |
| `PNS006` | **Razor Reflexes** | `Linked` / `PNS005` | — | `Dexterity / Added / Dexterity / 20`, `Accuracy / Added / Accuracy / 30` |
| `PNS007` | **Acumen Gateway** | `None` / — | — | `Intelligence / Added / Intelligence / 10` |
| `PNS008` | **Scholar's Focus** | `Linked` / `PNS007` | — | `Intelligence / Added / Intelligence / 15` |
| `PNS009` | **Astral Acuity** | `Linked` / `PNS008` | — | `Intelligence / Added / Intelligence / 20`, `Mana / Added / Mana / 20` |
| `PNS010` | **Triune Harmony** | `Linked` / `PNS005` | — | `Strength / Added / Strength / 8`, `Dexterity / Added / Dexterity / 8`, `Intelligence / Added / Intelligence / 8` |

#### Branch B — Direct Combat & Crit (`PNS011–PNS020`)

| ID | Name | Prerequisite (`type / prerequisiteNodeId`) | Alternative (`alternativeNodes`) | Keystone | Modifier (`type / mode / appliesTo / value`) |
|----|------|------------------------------------------|----------------------------------|----------|----------------------------------------------|
| `PNS011` | **Ember Conduit** | `Linked` / `PNS007` | — | No | `DamageMultiplier / Increased / Fire / 0.18` |
| `PNS012` | **Frost Conduit** | `Linked` / `PNS008` | — | No | `DamageMultiplier / Increased / Cold / 0.18` |
| `PNS013` | **Storm Conduit** | `Linked` / `PNS008` | — | No | `DamageMultiplier / Increased / Lightning / 0.18` |
| `PNS014` | **Keen Precision** | `Linked` / `PNS005` | — | No | `CriticalChance / Increased / All / 0.12`, `Accuracy / Increased / Accuracy / 0.10` |
| `PNS015` | **Rapid Incantation** | `Alternative` / `PNS011` | `["PNS016"]` | No | `SpellSpeed / Increased / Spell / 0.15`, `AttackSpeed / Increased / Attack / 0.10` |
| `PNS016` | **Heavy Invocation** | `Alternative` / `PNS011` | `["PNS015"]` | No | `DamageMultiplier / More / All / 0.18`, `SpellSpeed / Reduced / Spell / 0.08` |
| `PNS017` | **Devastating Criticals** | `Alternative` / `PNS014` | `["PNS018"]` | No | `CriticalMultiplier / Added / All / 0.40` |
| `PNS018` | **Measured Strikes** | `Alternative` / `PNS014` | `["PNS017"]` | No | `DamageMultiplier / Increased / All / 0.25`, `CriticalChance / Added / All / 0.05` |
| `PNS019` | **Rending Pierce** | `Linked` / `PNS012` | — | No | `ResistancePenetration / Added / All / 8.0` |
| `PNS020` | **Arcane Overload** | `Linked` / `PNS019` | — | **Yes** | `DamageMultiplier / More / Spell / 0.25`, `ResourceCost / Increased / Mana / 0.20` |

#### Branch C — DoT & Ailments (`PNS021–PNS030`)

| ID | Name | Prerequisite (`type / prerequisiteNodeId`) | Alternative (`alternativeNodes`) | Keystone | Modifier (`type / mode / appliesTo / value`) |
|----|------|------------------------------------------|----------------------------------|----------|----------------------------------------------|
| `PNS021` | **Noxious Fumes** | `Linked` / `PNS004` | — | No | `DamageOverTime / Increased / All / 0.18` |
| `PNS022` | **Searing Wounds** | `Linked` / `PNS021` | — | No | `DamageOverTimeMultiplier / Added / Fire / 0.20` |
| `PNS023` | **Venomous Fang** | `Linked` / `PNS021` | — | No | `DamageOverTimeMultiplier / Added / Chaos / 0.20` |
| `PNS024` | **Serrated Edge** | `Linked` / `PNS001` | — | No | `DamageOverTimeMultiplier / Added / Physical / 0.20` |
| `PNS025` | **Deep Caustic** | `Alternative` / `PNS023` | `["PNS026"]` | No | `DamageMultiplier / Increased / Acid / 0.22`, `DamageOverTime / Increased / Chaos / 0.15` |
| `PNS026` | **Spreading Blight** | `Alternative` / `PNS023` | `["PNS025"]` | No | `DamageOverTime / Increased / All / 0.28` |
| `PNS027` | **Lingering Agony** | `Alternative` / `PNS022` | `["PNS028"]` | No | `DamageOverTimeMultiplier / Added / Fire / 0.25`, `DamageOverTimeMultiplier / Added / Physical / 0.15` |
| `PNS028` | **Vile Acceleration** | `Alternative` / `PNS022` | `["PNS027"]` | No | `AttackSpeed / Increased / Attack / 0.12`, `DamageOverTimeMultiplier / Added / Chaos / 0.15` |
| `PNS029` | **Blighted Veins** | `Linked` / `PNS024` | — | No | `DamageMultiplier / Increased / Chaos / 0.20`, `DamageOverTime / Increased / Physical / 0.15` |
| `PNS030` | **Crimson Agony** | `Linked` / `PNS029` | — | **Yes** | `DamageOverTimeMultiplier / Added / All / 0.35`, `CriticalMultiplier / Reduced / All / 0.50` |

#### Branch D — Defense & Utility (`PNS031–PNS040`)

| ID | Name | Prerequisite (`type / prerequisiteNodeId`) | Alternative (`alternativeNodes`) | Keystone | Modifier (`type / mode / appliesTo / value`) |
|----|------|------------------------------------------|----------------------------------|----------|----------------------------------------------|
| `PNS031` | **Vital Vessel** | `Linked` / `PNS001` | — | No | `Health / Added / Health / 45`, `Health / Increased / Health / 0.08` |
| `PNS032` | **Deep Reservoir** | `Linked` / `PNS007` | — | No | `Mana / Added / Mana / 30`, `Mana / Increased / Mana / 0.10` |
| `PNS033` | **Aetheric Ward** | `Linked` / `PNS032` | — | No | `EnergyShield / Added / EnergyShield / 40`, `EnergyShield / Increased / EnergyShield / 0.15` |
| `PNS034` | **Phantom Stride** | `Linked` / `PNS004` | — | No | `Evasion / Added / Evasion / 60`, `Evasion / Increased / Evasion / 0.15` |
| `PNS035` | **Bastion of Ash** | `Alternative` / `PNS031` | `["PNS036"]` | No | `AllElementalResistance / Added / Resistance / 10.0`, `PhysicalResistance / Added / Resistance / 6.0` |
| `PNS036` | **Chaos Tempered** | `Alternative` / `PNS031` | `["PNS035"]` | No | `ChaosResistance / Added / Resistance / 18.0`, `Health / Added / Health / 35` |
| `PNS037` | **Quickened Cadence** | `Alternative` / `PNS032` | `["PNS038"]` | No | `CooldownReduction / Reduced / Cooldown / 0.12` |
| `PNS038` | **Frugal Channeling** | `Alternative` / `PNS032` | `["PNS037"]` | No | `ResourceCost / Reduced / Mana / 0.15`, `Mana / Added / Mana / 20` |
| `PNS039` | **Phase Acrobatics** | `Linked` / `PNS034` | — | **Yes** | `Evasion / More / Evasion / 0.30`, `BlockChance / Reduced / Shield / 10.0` |
| `PNS040` | **Iron Bulwark** | `Linked` / `PNS035` | — | **Yes** | `BlockChance / Added / Shield / 12.0`, `BlockEffectiveness / Added / Shield / 15.0`, `Evasion / Less / Evasion / 0.30` |

---

## 5. SPECIALIZATION **[D-P04]**

| Parameter | Value |
|-----------|-------|
| Earned | **1 per level after level 10** (first at level 11) |
| Total at level 80 | **70** |
| Purpose (post-slice) | unlock advanced skill variants |
| **Vertical slice scope** | **system only** — accrual, storage and respec work; **0 specialization skills exist** |

- Fixes `01` §7.2's "80 by max level" (would require 81 levels) and `04`'s
  `SpecializationPoints++` on *every* level-up.
- `10` Phase 3 criterion is reworded: *"Specialization point accrual working (content
  deferred)"*.

```csharp
public int SpecializationPoints { get; private set; }

void ApplyLevelUp()
{
    Level++;
    Health   += 4;   MaxHealth += 4;
    Mana     += 2;   MaxMana   += 2;
    AttributePoints += 3;
    if (Level > 10) SpecializationPoints++;
}
```

---

## 6. RESPEC

| System | Respec rule |
|--------|-------------|
| Passive nodes | free respec of **any taken node** in the slice; refunded points go back to the pool; nodes unlocked only by the respecced node are refunded too (cascade) |
| Attributes | full refund available at any time (slice) |
| Specialization | full refund (slice) |

Respec is intentionally permissive in the slice; a cost (gold/items) is a post-slice
economy decision (`14`).

---

## 7. IMPLEMENTATION NOTES

- `Level`, `ExperienceTotal`, `AttributePoints` (earned/spent per attribute),
  `PassivePointsSpent`, `SpecializationPoints`, `RespecLog` are all **persisted** (`13`).
- Derived values (`PassivePointsEarned`, `NextLevelXP`) are always **recomputed from Level**
  — never stored, so a formula change cannot desync saves.
- `LevelUp` publishes `LevelUpEvent`, `PassivePointGainedEvent`,
  `SpecializationPointGainedEvent` (`04` §5.3) — after the event budget is available, i.e.
  queued for the current tick, not fired re-entrantly (see `11` §8.3).
- All progression logic lives in the **pure C# core** (no Godot), unit-tested headlessly.

---

## 8. TEST CASES

| # | Case | Expected |
|---|------|----------|
| P1 | Fresh character | Level 1, 1 passive point, 0 spent, 0 specialization |
| P2 | Grant XP equal to NextLevelXP(1) exactly | Level 2, +4 Life, +2 Mana, +3 attribute points, passive stays 1 |
| P3 | Grant 10× NextLevelXP(1) in one call | multi-level-up handled in a single `while` loop |
| P4 | Level 80 | 237 attribute points total, 40 passive points, 70 specialization points |
| P5 | Passive formula at levels 1,2,3,79,80 | 1,1,2,40,40 |
| P6 | Spend 40 passives in a tree with 5 alt pairs | cannot take both sides of any pair; availability never negative |
| P7 | Respec a middle node | cascading refund, tree valid again |
| P8 | XP at level 80 | further XP ignored, no overflow |
| P9 | Save → load at level 40 | all point pools identical; derived values recomputed identically |

---

*Document maintained by development team. Created: 2026-01-05. See `00_Index_and_Decision_Log.md` §2.2 for all [D-P##] values.*
