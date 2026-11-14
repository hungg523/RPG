# WORLD MAP & ENCOUNTER SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** New spec — closes gaps **B6** (map/spawn/modifier rules) and **B10**
> (achievements) in `00_Index_and_Decision_Log.md` §4. Values marked **[D-##]** come from
> the decision log. Defines what `08` Phase 5 task 5.4/5.7 and Phase 6 tasks 6.1/6.2/6.5
> must implement; verified against `10` Phase 5/6 acceptance criteria.

---

## TABLE OF CONTENTS

1. [Content Scope](#1-content-scope)
2. [Map Model & Schema](#2-map-model--schema)
3. [Spawn System](#3-spawn-system)
4. [Map Modifiers](#4-map-modifiers)
5. [Endgame Tiers](#5-endgame-tiers)
6. [Area Transitions & Persistence](#6-area-transitions--persistence)
7. [Achievements](#7-achievements)
8. [Content Counts for the Slice](#8-content-counts-for-the-slice)
9. [Test Cases](#9-test-cases)

---

## 1. CONTENT SCOPE

`D-N01`: the vertical slice contains **exactly three areas**:

| ID | Area | Kind | Level | Notes |
|----|------|------|-------|-------|
| AR01 | **Ashen Fields** | campaign | 1–10 | tutorial flow, linear, exit → AR02 |
| AR02 | **Sunken Crypt** | dungeon | 10–20 | repeatable, has modifiers (`§4`) |
| AR03 | **Warlord's Keep** | endgame map | 20+ tiered (`§5`) | boss arena: The Warlord (`15` §7) |

Everything outside these three (Acts 1–3 structure of `01` §8.1, 10+ endgame maps of
`01` §9.3) is **post-slice content roadmap**, not slice scope. This spec defines the
*system* so post-slice content is data-only.

> **Region registry:** which areas exist beyond the slice, who owns which id block
> (Core / DLC1–3 / reserve), and how a new region attaches as data-only content is
> defined in `21_Narrative_Bible.md` §4 (narrative view) and `20_Story_and_Lore_Plan.md`
> §2.3 (id blocks). `16` defines the schema; `21` decides what fills it.

> **Narrative sheets:** AR04–AR08 are detailed in `21` §4.3; the resonance-site
> framework (AR09–AR30, 6 seeded at AR09–AR14) in `21` §4.4; full act order in `21` §7.4.

### 1.2 Full Core Area & Encounter Roster (`AR01–AR14`)

Beyond the 3 vertical-slice areas (`AR01–AR03`), Core expands along `21` §4.3–§4.4 and `22` §3/§7 across 8 campaign/hub areas and 6 seeded endgame Resonance Sites (using `23` §3.1 layout keys and `22` §6.4 environmental hazards):

| ID | Area Name | Kind | Act / Tier | Rec. Level | Layout (`23`) | Tileset (`22`) | Spawn Budget | Monster Pool | Hazards (`22` §6.4) | Boss / Sub-Boss (`15` §7.6) |
|----|-----------|------|------------|------------|---------------|----------------|--------------|--------------|---------------------|-----------------------------|
| `AR01` | **Ashen Fields** | Campaign | Act 1 (Slice) | 1–10 | `linear` | `fields` | 40 | `MON001–003` | — | — |
| `AR04` | **Hearthfall** | Hub (Safe) | Between acts | — | `hub` | `hub` | 0 (safe) | None | — | — |
| `AR05` | **The Glass March** | Campaign | Act 1 | 6–10 | `linear` | `glass` | 50 | `MON001–003` | `HZ_01 Ember Vent` | `SB01 Furnace-Speaker Vael` |
| `AR06` | **Cinderwatch** | Campaign | Act 1 climax | 10–14 | `rooms` | `watch` | 70 | `MON001, 002, 005` | `HZ_01 Ember Vent` | `B02 The Answering Flame` |
| `AR02` | **Sunken Crypt** | Dungeon | Act 2 (Slice) | 10–20 | `rooms` | `crypt` | 50 | `MON001–004` | `HZ_02 Black-Water Miasma` | `SB02 Kennel-Master Vorn` |
| `AR07` | **The Drowned Ossuary** | Campaign | Act 2 climax | 16–22 | `rooms` | `ossuary` | 80 | `MON001, 003, 004` | `HZ_02 Black-Water Miasma` | `B03 The Ossuary King` |
| `AR08` | **The Pass of Spears** | Campaign | Act 3 | 18–24 | `linear` | `pass` | 75 | `MON001, 004, 005` | `HZ_06 Sundered Shear-Line` | — |
| `AR03` | **Warlord's Keep** | EndgameMap | Act 3 / Endgame T1+ | 20+ | `arena_single` | `keep` | 60 | `MON001, 003–005` | `HZ_03 Ward-Laser Pylon` | `B01 The Warlord` |
| `AR09` | **Ashglass Caldera** | EndgameMap | Resonance (Fire) | 25+ | `arena_single` | `caldera` | 80 | `MON001, 002, 005` | `HZ_01 Ember Vent` | `B04 The Cinder-Stuck` |
| `AR10` | **Stillmere** | EndgameMap | Resonance (Cold) | 28+ | `rooms` | `mere` | 85 | `MON001, 004, 005` | `HZ_04 Still-Frost Patch` | `B05` (*Stillmere Variant*) |
| `AR11` | **Roarcliff** | EndgameMap | Resonance (Lightning) | 30+ | `linear` | `cliff` | 90 | `MON002, 004, 005` | `HZ_03 Ward-Laser Pylon` | `B05` (*Roarcliff Variant*) |
| `AR12` | **Weeping Fen** | EndgameMap | Resonance (Acid) | 32+ | `rooms` | `fen` | 95 | `MON001, 003, 004` | `HZ_05 Digesting Fen Pool` | `B05` (*Weeping Fen Variant*) |
| `AR13` | **Deepmouth** | EndgameMap | Resonance (Chaos) | 35+ | `crossroads` | `deep` | 100 | `MON003–005` | `HZ_02 Black-Water Miasma` | `B05` (*Deepmouth Variant*) |
| `AR14` | **The Sundered Mile** | EndgameMap | Resonance (Physical) | 38+ | `linear` | `road` | 110 | `MON001, 004, 005` | `HZ_06 Sundered Shear-Line` | `B06 The Mile-Warden` |

---

## 2. MAP MODEL & SCHEMA

### 2.1 MapData (authoritative fields → full JSON Schema in `18` §3)

```json
{
  "id": "AR03",
  "name": "Warlord's Keep",
  "kind": "EndgameMap",
  "recommendedLevel": 20,
  "tileset": "keep",
  "layout": "arena_single",
  "sizePreset": "Medium",
  "spawnBudget": 60,
  "spawnTableId": "LTT_AR03",
  "lootTableId": "LOT_AR03",
  "mapModifiersAllowed": true,
  "maxMapModifiers": 5,
  "exits": [ { "to": "AR01", "gate": "none" } ],
  "bossId": "B01",
  "achievementIds": ["ACH009"],
  "respawnPolicy": "OnEnter"
}
```

| Field | Meaning |
|-------|---------|
| `kind` | `Campaign` \| `Dungeon` \| `EndgameMap` — drives modifier eligibility and respawn policy |
| `layout` | authored layout key; `arena_single` for boss, `linear`/`rooms` otherwise |
| `spawnBudget` | total monster-cost points available (§3) |
| `respawnPolicy` | `OnEnter` (slice default) — monsters respawn when the player re-enters the area |
| `maxMapModifiers` | hard cap per map instance (5, `01` §9.2) |

### 2.2 Layout rules (slice)

- Maps are **authored rooms/corridors** (Godot scenes) with **procedural spawn placement**
  inside them — not fully procedural geometry. This keeps pathing, LOS and telegraphs
  controllable (`15` §8).
- Every area has: ≥1 spawn zone, ≥1 exit trigger, ≥1 checkpoint ( respawn point),
  and — for AR03 — a sealed boss arena (doors lock on boss aggro, unlock on boss death).

> **Layout keys** (`linear` / `rooms` / `hub` / `arena_single` / `crossroads`) are
> registered in `23` §3, together with geometry rules, room grammar, gates and pacing
> rules — this file consumes those keys and owns only the *encounter* side (§3–§7).

---

## 3. SPAWN SYSTEM

### 3.1 Spawn budget

Each area has a **spawn budget** (`spawnBudget`); monsters cost points:

| Monster | Cost |
|---------|------|
| Normal (M01–M03) | 1 |
| Elite (M04–M05) | 4 |
| Boss (B01) | 20 (funded separately, not from the shared budget) |

```
Rule: Σ(cost of live monsters in area) ≤ spawnBudget
```

When a monster dies, its cost returns to the pool and the spawner may respawn (subject to
`respawnPolicy` and the pacing rules below).

### 3.2 Spawn placement

```
SpawnWave(spawnTable, area, rng):
  1. candidates = spawn points with LOS to no player and ≥ 8 m from any player
  2. pack = weighted pick from spawnTable until budget for this wave (≤ 8 points) is spent
  3. distribute pack across 1–3 nearby spawn points (cluster, not spread)
  4. emit MonsterSpawnedEvent
```

| Rule | Value |
|------|-------|
| Minimum spawn distance from player | **8 m** (never on top of the player) |
| Max monsters spawned at once | 20 (wave cap; also respects `maxEntities` 1000, `D-T07`) |
| Respawn delay after a kill | **10 s** game clock (`D-T03`), only while player is in combat-free state |
| Pack composition | from `spawnTableId` (§3.3), deterministic per seed (`11` §8.4) |

### 3.3 Spawn tables

```
spawnTable = [ { monsterId, weight, minCount, maxCount, packTags[] } ]
```

Slice tables:

| Table | Contents |
|-------|----------|
| `LTT_AR01` | M01 ×80, M02 ×15, M03 ×5 |
| `LTT_AR02` | M01 ×50, M02 ×25, M03 ×20, M04 ×5 |
| `LTT_AR03` | M01 ×40, M03 ×25, M05 ×20, M04 ×15 + boss (funded separately) |

Elites in normal areas: the table's elite weights already encode rarity; **no separate
elite-roll step** in the slice (simpler than PoE's system).

---

## 4. MAP MODIFIERS

Resolves `01` §9.2's "additive **or** multiplicative" ambiguity: **fixed rule below —
no modifier decides its own stacking.**

### 4.1 Rules

| Rule | Value |
|------|-------|
| Max modifiers per map instance | **5** (`01` §9.2) |
| Eligible areas | `mapModifiersAllowed: true` → AR02, AR03 (not the tutorial) |
| Roll | on area entry, `N = 1..3` modifiers rolled (seeded RNG); player may add up to 5 pre-entry (post-slice UI — slice: fixed roll of 2 on AR02, 3 on AR03) |
| **Stacking** | all monster-side modifier values **sum into one additive group, then apply once** (same grouping philosophy as `11` §1.1); player-side modifiers likewise |
| Duration | until area cleared or player leaves |

### 4.2 Modifier catalog (slice — 5 modifiers, meets `10` §8 "5+ modifiers")

| ID | Name | Scope | Effect |
|----|------|-------|--------|
| MPD01 | **Empowered** | monster | +25 % monster damage (summed group) |
| MPD02 | **Fortified** | monster | +40 % monster HP |
| MPD03 | **Resistant** | monster | +15 to all monster resistances (clamped `D-C07`) |
| MPD04 | **Frail** | player | −10 % player maximum Health |
| MPD05 | **Rewarding** | loot | ×1.5 Rare and Unique weights (`14` §6.3) |

### 4.3 Scope check

- Monster-side modifiers apply to **all monsters in the area** including the boss
  (bosses included unless `MapData.mapModifiersApplyToBoss: false` — AR03 sets it to
  `true`, i.e. modifiers DO affect the Warlord in the slice).
- Player-side modifiers apply to the player only while inside the area.
- Modifier values are **flat additive percentages** — "additive or multiplicative" from
  `01` §9.2 is settled as *additive group, applied multiplicatively once* (`11` §1.3).

---

## 5. ENDGAME TIERS

### 5.1 Tier model

| Parameter | Rule |
|-----------|------|
| Tiers in slice | **4** (`01` §9.1 table: T1 Normal → T4 Boss encounters) |
| Unlock | all 4 unlocked at slice start for testing; normally: T1 after AR02 clear, T2+ cleared by beating the previous tier |
| Tier effect | `monsterLevel = 20 + (tier − 1) × 5` → 20 / 25 / 30 / 35 |
| Loot floor | `itemLevel ≥ tier × 8` (`14` §6.5) |
| XP | scaled by tier multiplier `1 + 0.25 × (tier − 1)` — feeds `19` §5.1 pacing |

### 5.2 Repeat loop

```
enter AR03 at tier T
  → roll map modifiers (§4.1)
  → fight through to boss arena
  → kill The Warlord → guaranteed Unique + 3 Rare (D-N05 / 15 §7.5)
  → tier T+1 unlocked; re-enter to repeat
```

The slice ends conceptually at T4 — this is the "endgame complete" exit criterion of
`10` §8.

---

## 6. AREA TRANSITIONS & PERSISTENCE

| Concern | Rule |
|---------|------|
| Transition | walk into exit trigger → `AreaTransitionEvent` → save at safe point (`13` §5.1) → load target area |
| Persistence | area state (cleared rooms, opened chests) is **not** saved mid-area in the slice — `respawnPolicy: OnEnter` regenerates spawns from the seed |
| Seed | each area entry draws a fresh seed from the save's RNG stream, so re-entry ≠ same layout |
| Save fields | `mapProgress` in `13` §2.1 stores: current area, highest tier unlocked, areas cleared |

---

## 7. ACHIEVEMENTS

Closes **B10**; implements `08` task 6.5 (`Progression/Achievements.cs`) and satisfies
`10` §8 "10+ achievements".

### 7.1 Model

```csharp
public class Achievement
{
    public string Id;            // ACH### (e.g., ACH001)
    public string Name;
    public string Description;
    public AchievementCategory Category;  // Combat, Progression, Loot, Endgame, Secrets
    public AchievementRequirement[] Requirements;  // all must hold (AND)
    public bool Hidden;          // not shown until unlocked
    public string RewardText;    // cosmetic label only — no mechanical reward in slice
}
```

- Achievements are **data** (JSON, schema in `18` §3), evaluated by a system that
  subscribes to domain events (`04` §5.3) — never polled.
- State (`achievements[]` unlocked ids) is persisted in `13` §2.1.
- Evaluation must be **event-driven and cheap**: each achievement stores a small progress
  counter updated only on relevant events (kill, level-up, item-found, area-clear).

### 7.2 Slice achievement list (12 — meets "10+")

| ID | Name | Requirement |
|----|------|-------------|
| ACH001 | First Blood | kill 1 monster |
| ACH002 | Cleared Out | kill 100 monsters |
| ACH003 | Untouchable | clear AR01 without taking damage |
| ACH004 | Ascendant | reach level 10 |
| ACH005 | Capstone | reach level 80 |
| ACH006 | Hoarder | have 20 items in inventory at once |
| ACH007 | Gilded | find a Rare item |
| ACH008 | Unique Taste | find a Unique item |
| ACH009 | Warlord Slayer | kill The Warlord (any tier) |
| ACH010 | Warlord Slayer (T4) | kill The Warlord at tier 4 |
| ACH011 | Modified | complete an area with 5 map modifiers active |
| ACH012 | Specialist | spend all 40 passive points |

### 7.3 Achievement evaluation rules

1. Achievements unlock **exactly once**; repeated events after unlock are no-ops.
2. Hidden achievements reveal their name/description only after unlock.
3. Achievement checks run after the event they listen to completes (queued per tick,
   budget rules `11` §8.3) — no re-entrant triggering mid-combat.
4. Migration-safe: achievements are content; missing ids in old saves are ignored
   (`13` §4.3).

---

## 8. CONTENT COUNTS FOR THE SLICE

| Content | Count | Source |
|---------|-------|--------|
| Areas | 3 (AR01–AR03) | `D-N01` (1 campaign + 1 dungeon + 1 endgame map) |
| Spawn tables | 3 | §3.3 |
| Loot tables | 3 (+ boss table) | `14` §6 |
| Map modifiers | 5 | §4.2 (meets `10` "5+") |
| Endgame tiers | 4 | §5.1 |
| Achievements | 12 | §7.2 (meets `10` "10+") |

---

## 9. TEST CASES

| # | Case | Expected |
|---|------|----------|
| W1 | Enter AR01 | Σ monster costs ≤ spawnBudget; all spawns ≥ 8 m from player |
| W2 | Kill a monster | cost returns to pool; respawn after 10 s game-clock |
| W3 | Pause game clock | respawn timer frozen (no wall clock, `D-T03`) |
| W4 | Roll 5 map modifiers | impossible — cap enforced at `maxMapModifiers` |
| W5 | MPD01 + MPD01-equivalent sources | summed into one group, applied once (not compounding) |
| W6 | MPD04 Frail | player max Health −10 % while in area, restored on exit |
| W7 | AR03 tier 4 | monsterLevel 35, loot ilvl ≥ 32, XP ×1.75 |
| W8 | Kill Warlord at T4 | ACH009 + ACH010 unlock; 1 Unique + 3 Rare drop |
| W9 | Achievement re-kill | unlocks once; second kill no-op |
| W10 | 12 achievements present | count check passes `10` §8 |
| W11 | Save with unknown achievement id | ignored, no crash (`13` §4.3) |
| W12 | Same area seed twice | identical spawn placement (determinism) |
| W13 | Exit and re-enter AR02 | fresh seed, `respawnPolicy: OnEnter` regenerates spawns |

---

*Document maintained by development team. Created: 2026-01-05. Closes gaps B6/B10 of
`00_Index_and_Decision_Log.md`. Spawn budgets follow `19` §6.3 (spawn-density targets).*
