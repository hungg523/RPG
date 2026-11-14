# MONSTER AI & BOSS SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** New spec — closes gaps **B4** (enemy AI) and **B5** (boss phase triggers)
> in `00_Index_and_Decision_Log.md` §4. Values marked **[D-##]** come from the decision
> log. This spec defines what `08` Phase 5 (`EnemyAI.cs`, `BossAI.cs`) must implement and
> is verified against `10` Phase 5 acceptance criteria.

---

## TABLE OF CONTENTS

1. [Design Goals](#1-design-goals)
2. [AI Architecture](#2-ai-architecture)
3. [Common AI States](#3-common-ai-states)
4. [Aggro & Targeting](#4-aggro--targeting)
5. [Monster Skill Usage](#5-monster-skill-usage)
6. [Monster Roster (Slice)](#6-monster-roster-slice)
7. [Boss Specification — The Warlord](#7-boss-specification--the-warlord)
8. [Pathing & Spatial Queries](#8-pathing--spatial-queries)
9. [Performance Rules](#9-performance-rules)
10. [Test Cases](#10-test-cases)

---

## 1. DESIGN GOALS

| Goal | Meaning |
|------|---------|
| **Readable** | Every monster behaviour must be inferable by the player within a few observations (telegraphed attacks, consistent wind-ups) |
| **Deterministic** | AI decisions use the seeded combat RNG (`11` §8.4) and the game clock (`D-T03`) — replays and simulations reproduce exactly |
| **Cheap** | AI must fit inside the **<1 ms combat tick** budget (`D-T09`); no per-tick pathfinding for distant monsters |
| **Data-driven** | Behaviour is described by JSON (`05` MonsterData + §6 of this spec), not hard-coded per monster |

**Out of slice:** flocking, cover systems, ranged-avoidance repositioning beyond simple
kiting, dynamic difficulty, multiplayer aggro sharing.

---

## 2. AI ARCHITECTURE

### 2.1 Component model

```
MonsterAI (per monster, pure C# core)
├── Blackboard      // current target, position, cooldowns, state timers
├── StateMachine    // one of the states in §3, ticked once per combat tick
├── Perception      // aggro check (§4), cheap — distance + LOS only
├── SkillSelector   // picks an available skill per §5 rules
└── Steering        // movement toward/away from target (§8)
```

- `MonsterAI.Tick(float dt)` is called from the main-thread combat loop (`D-T01`), once
  per combat tick (60 Hz, `D-T07`), synchronously (`D-T02`).
- The AI **never** mutates combat state directly — it emits *intents* (`MoveIntent`,
  `CastIntent`) that the combat executor validates and applies. This keeps AI testable in
  isolation and prevents AI from bypassing hit/resist rules.

### 2.2 Ticking budget

| Rule | Value |
|------|-------|
| AI tick rate | same as combat tick (60 Hz) — no separate AI Hz in the slice |
| Per-monster cost target | ≤ 2 µs average (500 monsters ≈ 1 ms total — shared with combat) |
| Perception checks | full check every tick for monsters within 30 m; otherwise every 10 ticks (staggered by entity id to avoid spikes) |
| Pathfinding | only when a new move goal is issued; re-path max **1×/sec** per monster |

---

## 3. COMMON AI STATES

Every non-boss monster uses this finite state machine. Bosses use §7's extended version.

| State | Entry condition | Behaviour | Exit condition |
|-------|-----------------|-----------|----------------|
| **Idle** | spawn / lost target | stand, play idle anim; perception runs | player enters aggro range (§4) |
| **Chase** | aggro acquired | steer toward target until in skill range | in range of an usable skill → `Windup` |
| **Windup** | skill selected | stationary, play telegraph anim for `windupMs`; **cannot be cancelled by AI** | timer elapsed → `Casting` |
| **Casting** | windup done | emit `CastIntent` (single, exactly once) | instant → `Recovery` |
| **Recovery** | cast done | stationary, vulnerable; lasts `recoveryMs` | timer elapsed → `Chase` or `Retreat` |
| **Retreat** | HP < `retreatThreshold` **and** `canFlee` | move away from target for `retreatMs` | timer elapsed or cornered → `Chase` |
| **Stunned** | hit caused stun (`11` §6.3) | no actions | stun duration elapsed |
| **Dead** | HP ≤ 0 | corpse, drop loot (`14` §6.1) | — |

### 3.1 State rules

1. **Windup is uninterruptible by the AI itself** — monsters do not cancel their own
   attacks. Players interrupt via Stun/Freeze (crowd control), which forces `Stunned`.
2. **Casting fires exactly once** per state entry (prevents multi-hit bugs).
3. A monster with **no usable skill** (all on cooldown / out of range) stays in `Chase`
   and performs a **melee basic attack** if `hasBasicAttack`, else keeps chasing.
4. State transitions are logged at `debug` level for the simulation harness (`19`).

---

## 4. AGGRO & TARGETING

### 4.1 Aggro rules

| Rule | Value |
|------|-------|
| Aggro radius | defined per monster in MonsterData (`aggroRadius`, slice: **12 m** normal, **20 m** elite/boss) |
| Line of sight | aggro requires LOS; monsters aggro through walls never (cheap raycast against static geometry only) |
| Leash radius | **30 m** from spawn point — beyond it the monster returns to spawn, heals to full, and drops combat (`ReturnToSpawn` re-uses `Chase` with `target = spawn`) |
| Leash reset | reaching spawn clears aggro and resets all cooldowns |
| First-hit aggro | any damage taken aggroes the monster on the attacker immediately |
| Persistent aggro | once aggroed, a monster keeps its target until target death, leash, or its own death — it does **not** re-check radius every tick |

### 4.2 Target selection (multi-target)

When a monster has multiple potential targets (player minions — post-slice; for the slice
there is only the player) the rule is:

```
1. Current target while it remains valid (alive, not leashed)
2. Else: the enemy that most recently damaged this monster (threat table, decaying ×0.9/sec)
3. Else: nearest enemy within aggro radius
```

Threat table exists even in the slice (single-entry) so the architecture does not need
rewriting when minions arrive.

### 4.3 Player targeting of monsters

The player's own targeting (skill target selection) is specified in `07`; this section is
monster-side only.

---

## 5. MONSTER SKILL USAGE

### 5.1 Skill selection algorithm

```
SelectSkill(monster, dt):
  1. candidates = monster.skills where:
       - cooldown ready (game clock, D-T03)
       - distance to target ∈ [minRange, maxRange]
       - resource/charges available (if any)
  2. if candidates empty → basic attack or keep chasing
  3. score each candidate:
       score = weight
              × rangeFit            // 1.0 at ideal range, decays to 0 at min/max edge
              × hpFit               // e.g. execute skills score higher below 30% target HP
              × (1 / (1 + cooldownRemaining))  // prefer ready, cheap skills
  4. pick highest score; tie-break by seeded RNG (deterministic)
  5. enter Windup
```

### 5.2 Cooldown & cadence

- Cooldowns count down on the **game clock** (`D-T03`) — never `DateTime.UtcNow` [X16].
- A monster **cannot** cast two skills back-to-back without entering `Recovery` first
  (global 0.2 s minimum gap between casts, `castGapMs` in MonsterData).
- Skills with `windupMs = 0` are instant basics; they still pass through `Windup → Casting`
  for uniform code paths (single tick each).

### 5.3 Telegraph requirements (readability)

Every skill that can deal > 10% of a player's expected EHP (`19` §2) **must** have:

| Requirement | Minimum |
|-------------|---------|
| Wind-up time | ≥ **400 ms** (≥ 600 ms for boss heavy hits) |
| Visual tell | distinct anim + VFX color keyed to damage type |
| Audio tell | distinct sound cue played at wind-up start |
| Hit shape | matches the telegraphed shape (no hidden hitbox growth) |

Skills failing this checklist are a **content bug** and fail review (`18` §4 validation).

---

## 6. MONSTER ROSTER (SLICE)

`D-N01`: **5 canonical monster templates (`MON001–MON005`) + 1 slice boss (`B01`)**. All values are
level-1 baselines scaled per `§6.1` & `19` §3.3 and validate against `05` §7.1 `MonsterData.json`.

| Data ID | Short ID | Name | Tier | Role | Base HP | Base Dmg | APS | Res (`Phys / Fire / Cold / Light / Acid / Chaos`) | AI (`aiBehavior` / Aggression) | Skills | Aggro / Leash |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `MON001` | M01 | **Hollow Thrall** | `Normal` | fodder melee | 60 | 8 (`Physical`) | 1.0 | `0 / -10 / -10 / -10 / 0 / 0` | `Balanced` / 50 | Basic claw (melee, 0 windup) | 12 / 30 m |
| `MON002` | M02 | **Cinder Acolyte** | `Normal` | ranged caster | 45 | 12 (`Fire`) | 0.9 | `0 / 25 / -15 / 0 / 0 / 0` | `Defensive` / 40 | Firebolt (ranged 12 m, 500 ms windup) | 12 / 30 m |
| `MON003` | M03 | **Plague Hound** | `Normal` | charger | 80 | 10 (`Chaos`) | 1.25 | `0 / 0 / 0 / -10 / 20 / 20` | `Aggressive` / 85 | Lunge (gap-close 8 m, 400 ms windup) | 12 / 30 m |
| `MON004` | M04 | **Bone Guard** | `Elite` | elite tank | 260 | 18 (`Physical`) | 0.85 | `25 / 0 / 15 / -15 / 0 / 0` | `Defensive` / 60 | Shield Slam (melee, 600 ms windup), block 30 % | 20 / 30 m |
| `MON005` | M05 | **Storm Siren** | `Elite` | elite caster | 180 | 22 (`Lightning`) | 1.10 | `0 / 0 / 15 / 35 / -10 / 10` | `Aggressive` / 75 | Chain Spark (ranged, 500 ms), Scream (AoE 4 m, 700 ms) | 20 / 30 m |
| `B01` | B01 | **The Warlord** | `Boss` | slice boss | **5000** | 100 (`Physical/Fire`) | 1.0 | `25 / 35 / 10 / 10 / 10 / 15` | `Aggressive` / 90 | see `§7` | 20 / no leash (arena) |

### 6.1 Monster stat model

```
MonsterStats = BaseStats(monsterType)
             + AreaScaling(areaLevel)        // campaign areas, `16` §3
             + MapModifierScaling(mapMods)    // endgame, `16` §4
             + RarityMods(rarity, mods)       // §6.2
```

- Monster damage/HP scale with area level using the same curve family as XP (`12` §1.2),
  coefficients tuned in `19`.
- Elites get `×4 HP, ×1.5 damage` over normal; boss values are authored directly (5000 HP,
  `D-N04`).
- Monsters use the **same damage pipeline** as players (`11` §2) — enemies clamp resist to
  `[−50, +75]` (`D-C07`), crit 200 % (`D-C04`), hit formula (`D-C14`).

### 6.2 Rarity tiers & monster modifiers (PoE-style)

Monsters roll **affixes the same way items do** — this is the PoE rare-mod system,
adapted to the slice's smaller scale.

#### Rarity tiers

| Tier | HP × | Dmg × | Mods rolled | Name display | Color |
|------|------|-------|-------------|--------------|-------|
| Normal | 1.0 | 1.0 | 0 | plain name | white |
| **Magic** | 2.0 | 1.3 | **1** | `[ModName] Name` | blue |
| **Rare** | 4.0 | 1.5 | **2–3** | generated `[Prefix] Name [Suffix]` (reuse `14` §4 wordlists) | yellow |
| Unique | authored | authored | authored (0–2) | authored name | orange |
| Boss | authored | authored | none (phases only, §7) | — | — |

> Elites in `01` §8.3 = Magic/Rare/Unique tiers; the roster's M04/M05 (§6) are **Rare
> templates** — their stat block already includes the ×4/×1.5 multipliers.

#### Monster mod pool (slice — 10 mods)

All mods are data (`MonsterMod` schema → `18` §3 addendum) and apply **globally to that
monster instance** while it lives.

| ID | Name | Scope | Effect |
|----|------|-------|--------|
| MM01 | **Vigorous** | defensive | +50 % max HP (multiplicative with rarity) |
| MM02 | **Resistant** | defensive | +20 all resistances (clamped `D-C07`) |
| MM03 | **Armored** | defensive | +25 % reduced incoming **Physical** damage (single `Less` factor) |
| MM04 | **Swift** | offensive | +25 % attack/cast speed |
| MM05 | **Vicious** | offensive | +40 % damage |
| MM06 | **Volatile** | on-death | explodes on death: 50 % of monster max HP as Fire in 4 m, 600 ms telegraph |
| MM07 | **Plaguebearer** | aura | 5 m aura: applies Poison (STE) to players inside, 20 DPS, re-applied every 1 s |
| MM08 | **Frenzied** | on-hit | +10 % attack speed per 20 % of missing player HP (min ×1.0, max ×1.5) |
| MM09 | **Unstoppable** | control-immune | immune to Stun and Freeze (still slowed) |
| MM10 | **Cold-Blooded** | damage | attacks convert 30 % Physical → Chaos (`D-C16` rules apply) |

#### Generation rules

```
RollMonsterMods(rarity, monsterType, areaLevel, rng):
  1. count = Magic:1, Rare:2 (3 if areaLevel ≥ 20), Unique: authored, else 0
  2. pool  = modPool filtered by monsterType.tags (e.g. casters don't roll Swift melee-only variants — slice: no tag filter, all 10 eligible)
  3. pick `count` DISTINCT mods (weighted; MM06/MM07 weight 50, others 100)
  4. assert no duplicate mod id on one monster
```

- Mods roll **once at spawn** from the area seed (`16` §6) — deterministic, saved only
  through the area seed, not per-monster (respawn = fresh roll).
- **Stacking:** mod effects enter the monster's stat aggregation using the same modifier
  rules as players (`11` §1.3): MM01/MM05 are `More` factors (never compound with map
  modifiers in an additive group), MM02/M04 use the standard groups. Map modifiers
  (`16` §4) and monster mods are **separate sources** — both apply, order per `11` §2.
- **Readable:** Rare monsters show their mod list as small icons + names in the health
  bar header (`17` §3.2); on-death mods (MM06) show a ground telegraph before the
  explosion. Any mod that changes outgoing damage type (MM10) recolors the hit VFX.
- **Balance:** a Rare with 3 damage mods must still respect `19` §4.2 TTK — the
  simulator's monster-mod matrix (`19` §8, add scenario "rare_worst_mods") asserts this.
- **Out of slice:** PoE-style mod *interactions* (e.g. "Volatile + Plaguebearer" combo
  tables), modifier-specific rewards, and Nemesis-style升级 mods are post-slice.

---

## 7. BOSS SPECIFICATION — THE WARLORD

### 7.1 Overview **[D-N04]**

| Parameter | Value |
|-----------|-------|
| HP | **5000** |
| Phases | 3, by HP threshold |
| Arena | fixed, boss leashed to arena (no flee) |
| Loot | guaranteed **1 Unique + 3 Rare + 1 Skill/Support Gem** per `D-N05` / `14` §6.3 (zero currency) |

### 7.2 Phase triggers (authoritative)

| Phase | HP range | Trigger |
|-------|----------|---------|
| 1 | 100 % – 67 % | initial |
| 2 | 66 % – 33 % | HP crosses ≤ 66 % → transition |
| 3 | 33 % – 0 % | HP crosses ≤ 33 % → transition |

Transitions are **HP-threshold only** — no timer-based phases, no add-phase in the slice.
On transition the boss:

1. becomes ** unstoppable** (immune to Stun/Freeze) for the transition duration,
2. plays a 1.5 s transition animation (player can keep attacking),
3. swaps its skill set (§7.3),
4. emits `BossPhaseChangedEvent` (`04` §5.3).

### 7.3 Skill set per phase

| Phase | Skills (windup) | Notes |
|-------|-----------------|-------|
| 1 | Cleave (600 ms), Ground Slam (800 ms, AoE 5 m) | standard melee |
| 2 | + Fire Wall (700 ms), + Summon2 Hollow Thralls (once per phase) | adds are normal M01 |
| 3 | **Ultimate: Warlord's Wrath** — see §7.4 | immune-window loop |

### 7.4 Phase 3 ultimate cycle **[D-N04]**

The wording conflict in `06A` §4.3 ("takes 100 % damage" vs "invulnerable except 5 s
windows") is resolved as follows — these are two *separate* statements:

```
Ultimate cycle (repeats until boss dies):
  1. Boss channels Warlord's Wrath for 10 s:
       - boss DEALS 100 % (full) damage — no outgoing penalty
       - boss is IMMUNE to all damage during the channel
  2. Vulnerable window: 5 s — immunity drops, boss takes 100 % damage
  3. back to 1
```

| Sub-state | Duration | Boss takes damage | Boss deals damage | Player win condition |
|-----------|----------|-------------------|-------------------|----------------------|
| Channel (immune) | 10 s | **0 % (immune)** | 100 % | survive + CC the boss to stall the channel |
| Vulnerable window | 5 s | **100 %** | 100 % | burst damage here |

- **Immunity** means `DamageTaken = 0` after the full pipeline (hit still registers,
  `HitResult` shows `Immune = true` so players see "Immune" text — no wasted feedback).
- **Crowd control during the channel:** Stun/Freeze *pause the channel timer* (do not
  remove immunity) — this is the intended skill expression: CC extends the window's start,
  not the vulnerability itself. Hard CC immunity during the channel itself: boss is
  unstoppable during channel, but the *cast bar* can be paused by Stun applied in the
  first 200 ms of the channel (small reaction window). **Slice simplification:** CC
  pauses channel timer at any time; boss is immune to *interrupt* but not to *duration
  pause*. Final call: **pause works, immunity stays** — keeps player power meaningful
  without removing the survival test.
- Boss can die only in a vulnerable window (or from DoTs applied during one — DoT
  snapshot continues ticking through immunity, but **damage application is suppressed**
  while immune; it resumes in the window). *Slice rule: DoT damage is fully suppressed
  during immunity, instances do not expire faster either (freeze their remaining
  duration).*

### 7.5 Boss loot (authoritative summary)

On death, in addition to normal rolls (`14` §6.2): **guaranteed 1 Unique** (from the
boss's authored unique pool, `requiredItemLevel` satisfied) + **3 Rare** items + **1 Skill or Support Gem** (`D-N05`; zero currency). See `14` §6.3.

### 7.6 Full Core Boss & Sub-Boss Roster (`B01–B06`, `SB01–SB02`)

Aligned with `21` §7.5 & §14 and `16` §1.2, every Core boss uses the telegraph rule (`≥ 400 ms` windup for hits `> 10 %` player EHP, A14), `60 Hz` deterministic AI, and `D-N05` loot:

| ID | Name | Area (Role) | Level | Base HP | Phases (Thresholds) | Primary Elements | Drop Affinity |
|----|------|-------------|-------|---------|---------------------|------------------|---------------|
| `B01` | **The Warlord** | `AR03` (Act 3 climax / Endgame) | 20+ | 5000 | 3 (`100–67 / 66–33 / 33–0%`) | Physical / Fire / Lightning | `UNI001` (*The Long Vigil*) |
| `B02` | **The Answering Flame** | `AR06` (Act 1 climax) | 12 | 2200 | 2 (`100–51 / 50–0%`) | Fire | `UNI002` (*Vestment of the Rapt*) |
| `B03` | **The Ossuary King** | `AR07` (Act 2 climax) | 20 | 3600 | 2 (`100–51 / 50–0%`) | Physical / Chaos | `UNI003` (*Oathbound Greathelm*) |
| `B04` | **The Cinder-Stuck** | `AR09` (Fire Resonance) | 25+ | 4500 | 3 (`100–67 / 66–33 / 33–0%`) | Fire / Physical | `UNI004` (*Hound-Tooth Dirk*) |
| `B05` | **The Plane-Bound Chorus** | `AR10–AR13` (Cold/Light/Acid/Chaos Resonance) | 25+ | 4800 | 3 (`100–67 / 66–33 / 33–0%`) | Plane-keyed (see variants) | `UNI005` (*Siren's Circuit*) |
| `B06` | **The Mile-Warden** | `AR14` (Physical Resonance) | 35+ | 5500 | 3 (`100–67 / 66–33 / 33–0%`) | Physical | `UNI006` (*Signet of the Unremembered*) |

#### Boss Mechanics Beyond `B01` (`B02–B06`)

- **`B02` — The Answering Flame (`AR06 Cinderwatch`, 2 phases):**
  - *Phase 1 — The Cantor (100–51% HP):* `Ember Hymn` (`600 ms` windup, `8 m` `60°` Fire cone + `Ignite` `STE001`), `Searing Vent` (`700 ms` windup, activates `3 m` `HZ_01` ember vents for `6 s`), `Call the Congregation` (at `75%` HP, summons `2 × MON002 Cinder Acolytes`).
  - *Phase 2 — The Answer (50–0% HP):* `1.5 s` unstoppable transition (ignites Corvin's empty room per `21` §14.2); unlocks `Baptismal Surge` (`900 ms` windup, expanding arena ring Fire wave blocked by stone hymn-pillars LOS) and `Crater's Breath` (`500 ms` windup, `4 m` targeted Fire burst).
- **`B03` — The Ossuary King (`AR07 The Drowned Ossuary`, 2 phases):**
  - *Phase 1 — The Court (100–51% HP):* Seated on the drowned throne; `Royal Decree` (`650 ms` windup, `12 m` Chaos/Physical line wave), `Present Arms` (summons `2 × MON004 Bone Guards` on nod cue, `18 s` CD), `Black-Water Petition` (`700 ms` windup, spawns three `3 m` `HZ_02` Chaos pools).
  - *Phase 2 — Abdication (50–0% HP):* Stands before the wall of names (`21` §14.3); `Rising Tide` floods the outer arena ring with `HZ_02 Black-Water Miasma` (forcing inner-ring close-range positioning), `Sovereign Cleave` (`750 ms` windup, `5 m` `180°` Physical/Chaos arc), and `Weight of Names` (`800 ms` windup, `6 m` AoE slam + `Slow` `STE008`).
- **`B04` — The Cinder-Stuck (`AR09 Ashglass Caldera`, 3 phases):**
  - Core signature: `Glass-Rim Eruption` (`700 ms` windup, `4 m` Fire/Physical glass shrapnel AoE), `Molten Tether` (`600 ms` windup, sustained Fire beam linking player toward crater center), and Phase 3 `Caldera Inversion` (`850 ms` windup, pulls shadows and `HZ_01` fire waves inward toward the crater rim).
- **`B05` — The Plane-Bound Chorus (`AR10–AR13`, 3 phases, plane-keyed variant per site):**
  - *`AR10` Stillmere [Cold — The Mid-Splash Warden]:* `Suspended Wave` (`750 ms` windup, shatter cone + `Freeze` `STE005`), `Mirror-Ice Ring` (`HZ_04` hazard rings).
  - *`AR11` Roarcliff [Lightning — The Unfinished Strike]:* `Grounding Arc` (`600 ms` windup, chaining Lightning bolt + `Shock` `STE006`), `Fulgerite Pylon` (`HZ_03` sweeping beams).
  - *`AR12` Weeping Fen [Acid — The Fen-Maw]:* `Caustic Bile` (`700 ms` windup, `5 m` Acid spray + stacking `Poison` `STE002`), `Digesting Mire` (`HZ_05` pools).
  - *`AR13` Deepmouth [Chaos — Breath of the Sink]:* `Exhaled Rift` (`800 ms` windup, short-range blink + `5 m` Chaos burst), `Unmapped Pull` (`HZ_02` shifting suction pools).
- **`B06` — The Mile-Warden (`AR14 The Sundered Mile`, 3 phases):**
  - Core signature: `Milestone Slam` (`700 ms` windup, `5 m` Physical shockwave + `Stun` `STE007`), `Folded-Road Charge` (`650 ms` windup, twin-corridor line dash across `HZ_06` shear seams), and Phase 3 `Barricade of Spears` (summons destructible spear walls + `Bleed` `STE004` pressure aura).

#### Optional Wing / Side Bosses (`SB01–SB02`)

Side bosses are single-phase optional encounters seated in dead-end wings or convoy pockets (`1 phase`, guaranteed **1 Rare + 1 Skill/Support Gem**, no Unique guarantee):

| ID | Name | Area & Pocket | Level | HP | Element | Signature Mechanics |
|----|------|---------------|-------|----|---------|---------------------|
| `SB01` | **Furnace-Speaker Vael** | `AR05 The Glass March` (eastbound wagon pocket) | 9 | 1400 | Fire / Physical | `Convoy Brand` (`600 ms` windup, `10 m` Fire line) + `Warded Wagon Shield` (grants defensive buffer to nearby `MON002`) |
| `SB02` | **Kennel-Master Vorn** | `AR02 Sunken Crypt` (dead-end kennel wing) | 15 | 2000 | Chaos / Acid | `Pack Call` (`700 ms` windup, summons `3 × MON003 Plague Hounds`) + `Corrupted Lash` (`550 ms` windup, `6 m` Chaos cone + `Poison` `STE002`) |

---

## 8. PATHING & SPATIAL QUERIES

| Concern | Slice decision |
|---------|----------------|
| Navigation | **pre-baked NavMesh per area** (Godot `NavigationRegion2D` or grid fallback); monsters request paths via the adapter layer only (`src/Godot/`), core receives a waypoint list |
| Steering | seek/arrive toward next waypoint; separation from other monsters (simple radius repulsion, no flocking) |
| Obstacle avoidance | NavMesh handles it; AI never raycasts for walls except LOS for aggro/cast (static geometry only) |
| Range queries | spatial hash grid, cell size 4 m, rebuilt when entities move > 1 m — used for aggro, targeting, AoE candidate collection |
| Dead reckoning | monsters interpolate position between ticks for rendering; combat uses authoritative positions only |

---

## 9. PERFORMANCE RULES

1. **No allocations in `Tick()`** — reuse blackboard, candidate lists (pooled), and
   intent structs (matches `02` §6.2 zero-allocation target).
2. **Staggered perception** (§2.2) prevents all monsters checking aggro on the same tick.
3. **Dormant AI**: monsters beyond 50 m from any player tick at 10 Hz (every 6th tick);
   state timers still advance by accumulated `dt` so no behaviour drifts.
4. **Dead monsters** stop ticking entirely ( corpse handled by render/loot systems).
5. The AI must not call `FindPath` more than once per monster per second (§2.2).

---

## 10. TEST CASES

| # | Case | Expected |
|---|------|----------|
| A1 | Player enters 12 m with LOS | monster transitions Idle → Chase within 1 tick |
| A2 | Player behind wall within 12 m | no aggro |
| A3 | Monster dragged 31 m from spawn | returns to spawn, heals full, cooldowns reset, de-aggros |
| A4 | Skill on cooldown, no basic attack | stays in Chase, never enters Windup with null skill |
| A5 | Windup started, player moves out of range | windup **completes** (uninterruptible by AI), cast fires, then re-Chase |
| A6 | Two casts in a row | impossible — ≥ `castGapMs` recovery enforced |
| A7 | Cooldown decrement | uses game clock; pausing the game clock freezes cooldowns |
| A8 | Boss at 66 % HP | phase 2 transition fires exactly once; event emitted |
| A9 | Boss phase 3 channel | damage taken = 0, boss outgoing = 100 % |
| A10 | Boss vulnerable window | damage taken = 100 % (post-pipeline), dies → loot per §7.5 |
| A11 | DoT applied before immunity | suppressed during immunity, resumes in window, does not expire |
| A12 | Determinism: same seed, same inputs | identical AI decisions over 10 min sim (replay test) |
| A13 | 500 monsters off-screen | AI + combat tick stays < 1 ms (profiler assertion, `D-T09`) |
| A14 | Telegraph checklist | every skill > 10 % expected player EHP has ≥ 400 ms windup (content lint) |
| A15 | Elite aggro radius 20 m | verified vs normal 12 m |

---

*Document maintained by development team. Created: 2026-01-05. Closes gaps B4/B5 of
`00_Index_and_Decision_Log.md`. Balance values follow `19` §3.3 (baseline & scaling
targets).*
