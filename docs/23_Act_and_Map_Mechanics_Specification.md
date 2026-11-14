# ACT & MAP MECHANICS SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** New spec — closes two gaps in `00_Index_and_Decision_Log.md` §4:
> **act mechanics undefined** (acts exist as narrative in `01` §8.1 / `21` §7 but have
> no data model, gates or completion rules) and **layout grammar undefined** (`16` §2.1
> references `layout` keys but never registers them). `16` remains authoritative for
> **encounters** (spawns, modifiers, tiers, transitions, achievements); this document
> owns **act flow, layout keys, gates, checkpoints and pacing**. Pacing *numbers* live
> in `19` (never here); canon order lives in `21` §7.4 (this doc must match it).

---

## TABLE OF CONTENTS

1. [Purpose & Scope](#1-purpose--scope)
2. [Act Model](#2-act-model)
3. [Layout Grammar](#3-layout-grammar)
4. [Act Gates & Progression](#4-act-gates--progression)
5. [Pacing](#5-pacing)
6. [Checkpoints, Death & Re-entry](#6-checkpoints-death--re-entry)
7. [Difficulty & Reward Curve](#7-difficulty--reward-curve)
8. [Act Schema (draft)](#8-act-schema-draft)
9. [Acceptance Criteria](#9-acceptance-criteria)
10. [Test Cases](#10-test-cases)
11. [Content Counts for the Slice](#11-content-counts-for-the-slice)

---

## 1. PURPOSE & SCOPE

### 1.1 Boundary (who owns what)

| Concern | Owner |
|---------|-------|
| Spawn budgets/tables, map modifiers, endgame tiers, transitions, achievements | `16` |
| Scene look, palette, vignettes, readability colors | `22` |
| Narrative order, story beats, act meaning | `21` §7 |
| Pacing **numbers** (clear times, TTK, XP) | `19` / `12` |
| **Layout keys & room grammar** | **this document §3** |
| **Act data model, gates, completion, unlocks** | **this document §2/§4** |
| **Pacing rules (qualitative), checkpoints, death flow** | **this document §5/§6** |

### 1.2 Two truths that must agree

- `21` §7.4 fixes the **narrative** act order (story hand-offs).
- This doc fixes the **mechanical** act order (gates, unlocks, save state).
- Acceptance **A8** cross-checks them; a change to one requires a change to the other
  (recorded in `00` §6).

---

## 2. ACT MODEL

### 2.1 Definitions

| Term | Meaning |
|------|---------|
| **Act** | an ordered group of areas with an entry condition, a **completion condition**, and unlocks it grants |
| **Hub** | a safe act-adjacent area (AR04) with no spawns; sits *between* acts (`21` §7.4) |
| **Route** | the ordered area list of an act (`areaIds[]`) — linear in the slice |
| **Gate** | the condition that opens the act's exit to the next act (§4) |

- Core has **3 acts** (`01` §8.1) + 1 hub + endgame (post-slice expansion of the
  slice's one-area-per-act structure, `16` §1).
- The **slice** implements the model with exactly one area per act (AR01/AR02/AR03)
  and **no hard gates** — linear exits per `16` §6.

### 2.2 Act ids

Acts are content (`18` pipeline) and get an id block, allocated like every other type
(`20` §2.3 rule):

| Owner | Acts | Reserve |
|-------|------|---------|
| Core | ACT01 – ACT09 | — |
| DLC 1 / 2 / 3 | ACT10 – ACT14 / ACT15 – ACT19 / ACT20 – ACT24 | ACT25 – ACT99 |

Pattern: `^ACT[0-9]{2}$`. Slice uses **ACT01, ACT02, ACT03** only.

### 2.3 Core act map (mechanical view — must match `21` §7.4)

| Act | Id | Route | Completion condition (Core) | Grants |
|-----|----|-------|------------------------------|--------|
| 1 — The Beginning | ACT01 | AR01 → AR04(hub) → AR05 → AR06 | **B02 killed** (AR06) | AR06 exit sealed after? no — unlocks hub routes west/east + `ACH013` |
| 2 — The Challenge | ACT02 | AR04 → AR02 → AR07 | **B03 killed** (AR07) | unlocks AR08 route + `ACH014`; arms T2 (`21` §14.3) |
| 3 — The Endgame | ACT03 | AR04 → AR08 → AR03 | **B01 killed** (AR03) | **endgame unlock** (resonance sites) + `ACH015` |
| Endgame | ACT04 (reserve) | AR09–AR14 seeded (`AR15–AR30` reserve) | n/a — repeatable tiers (`16` §5) | tier ladder |

Slice mapping: ACT01 = AR01 only, ACT02 = AR02 only, ACT03 = AR03 only; completion
conditions in the slice are **exit reached** (no bosses gate, `16` §6).

---

## 3. LAYOUT GRAMMAR

`MapData.layout` (`16` §2.1) is a key from this registry. New keys (DLC) append rows.

### 3.1 Layout key registry

| Key | Semantics | Used by | Constraints |
|-----|-----------|---------|-------------|
| `linear` | corridor chain with side pockets; exactly one main path, direction of travel obvious | AR01, AR05, AR08 | ≥ 2 spawn zones; 1 breather room (§3.3); checkpoint at midpoint |
| `rooms` | hub-and-spoke room graph; ≥ 2 dead-end branches (optional loot, post-slice) | AR02, AR07 | every dead end holds ≥ 1 spawn zone; no branch is the *only* way forward |
| `hub` | safe center with exits to routes | AR04 | **no spawn zones**; ≥ 3 exits; full ambience rest (`22` §7) |
| `arena_single` | one sealed room, doors on both sides | AR03 (boss) | doors lock on boss aggro, unlock on boss death (`16` §2.2); ≥ 1 checkpoint *outside*; clear floor ring (§3.4) |
| `crossroads` | act junction, multiple gated exits | post-slice reserve | exits map 1:1 to act gates (§4) |

### 3.2 Geometry rules

| # | Rule |
|---|------|
| G-1 | Layout is authored static geometry (`16` §2.2) — deterministic, seed affects spawns only (`11` §8.4) |
| G-2 | Every exit trigger is reachable **without killing** anything except where a gate (§4) explicitly says otherwise — no soft-locks |
| G-3 | ≥ 1 checkpoint per area (respawn point, `16` §2.2); boss arenas additionally checkpoint *outside* the locked doors |
| G-4 | Spawn pockets are visible from the main path (pairs with `22` R-4) and satisfy `16` §3.2's ≥ 8 m rule in the *authored* geometry, not just at runtime |
| G-5 | Vignettes (`22` §5 S4) sit in breather rooms or sightlines of the main path — never in dead space |
| G-6 | No L2 prop may overlap spawn/exit/checkpoint zones (`22` L-3) |

### 3.3 Room grammar (the pacing unit)

```
entry pocket (safe, vignette) → combat room → breather → combat room … → exit/gate
```

- A **breather** is a non-spawn pocket: ≥ 1 vignette or lore prop, ambience moment,
  zero monsters. It is the unit of pacing rule **P-1** (§5).
- An act's route is a chain of these units; the **last third** of an area escalates
  (rule P-2).

### 3.4 Boss arena contract

| Element | Rule |
|---------|------|
| Doors | lock on `BossAggro`, unlock on boss death (`16` §2.2) |
| Floor ring | ≥ 1 clear ring around the boss, no L1 pillars inside (`22` R-3) |
| Checkpoint | outside the doors; a wipe resets the boss deterministically (full state, `11` §8.4) |
| Exit after death | arena exit opens toward the act's next route; boss never re-locks (per save state, `13`) |

---

## 4. ACT GATES & PROGRESSION

| # | Rule |
|---|------|
| **T-1** | **Slice:** no hard gates — linear exits (`16` §6); act completion = next area reached |
| **T-2** | **Core:** gates are **boss-kill conditions** (§2.3) — the act exit unlocks on completion; state is saved (`13` §2), definitions are not |
| **T-3** | **No hard level gates, ever.** Areas *recommend* a level (`recommendedLevel`, display-only); monsters scale (`16` §3, `19` §3.3). Hard level walls contradict the classless design (D-I03) and the open-world DLC model |
| **T-4** | Hub (AR04) opens when ACT01's route reaches it (after AR01); it is reachable from every act's route — the hub-between-acts rule of `21` §7.4 |
| **T-5** | **DLC attach:** new regions/acts attach as new exits from an existing hub or area (`21` §4.2) — data only; a DLC act uses its owner's id block (§2.2) |
| **T-6** | Gate conditions are data (`ActData.gate`, §8) — adding a gate never requires code |

---

## 5. PACING

### 5.1 Pacing knobs (all data)

| Knob | Owner |
|------|-------|
| Layout length & breather count | `23` §3 (this doc) |
| Spawn budget & table weighting | `16` §3 |
| Checkpoint spacing | G-3 |
| Boss door lock & floor ring | §3.4 |
| Ambience / music intensity | `22` §4 |
| Clear-time & TTK **numbers** | `19` §6.3 / §3.1 |

### 5.2 Pacing rules

| # | Rule |
|---|------|
| **P-1** | **No dead air:** the maximum quiet stretch in an act route is **one breather room**; after it, something is always waiting |
| **P-2** | **Escalation:** the last third of an area carries the heaviest packs and the elites (`16` §3.3 weighting); an area never ends on its easiest room |
| **P-3** | **Boss preamble:** every boss gate is preceded by ≥ 1 breather + the outside checkpoint — the player always gets one clean look before the lock |
| **P-4** | **Hub = full rest:** AR04 has zero spawns and full ambience (`22` §7); it is the rhythm break between acts |
| **P-5** | Pacing changes are data only; every change is re-verified against `19` §8 (simulator) — pacing bugs are balance bugs |

### 5.3 Slice pacing targets (authoritative copy lives in `19` §6.3)

| Metric | Target |
|--------|--------|
| First full clear AR01 | ≤ 5 min |
| First full clear AR02 | ≤ 6 min |
| AR03 to boss arena (T1) | ≤ 4 min |
| B01 TTK | 45 – 90 s (`19` §3.1) |

Full-Core act duration targets are authored in `19` at W2 — never in this file.

---

## 6. CHECKPOINTS, DEATH & RE-ENTRY

| Event | Behavior | Authority |
|-------|----------|-----------|
| Death | respawn at last checkpoint reached; **no penalty** in the slice | `12` §1.1 |
| Boss wipe | respawn at the *outside* checkpoint; boss resets to full state deterministically | §3.4, `11` §8.4 |
| Area re-entry | `respawnPolicy: OnEnter` — full spawn budget returns | `16` §2.1 |
| Save & load | position/area state persisted; definitions re-read from content | `13` §2 |
| Checkpoint persistence | checkpoints are gameplay state; whether a reached checkpoint survives a quit is defined by `13` (save contents), not here | `13` |

---

## 7. DIFFICULTY & REWARD CURVE

| # | Rule |
|---|------|
| **C-1** | Monster scaling follows `19` §3.3 (TTK invariance ±30 % at lv 1/10/40/80) — acts change *composition and layout*, not the TTK treadmill |
| **C-2** | XP comes from kills + area completion (`12` §1.2); acts add **no** separate XP faucet (no double-dip) |
| **C-3** | Act rewards are **unlocks + achievements** (`16` §7) — no gold (economy post-slice, `00` §5), no skill points (D-P01/`12`), no stat bonuses gated behind acts |
| **C-4** | Teaching order: Act 1 introduces at most the mechanics `01` §8.1 assigns to it; a later act never introduces a *system* the previous act needed (it may introduce monsters/mods) |
| **C-5** | Endgame tiers are a separate ladder (`16` §5) — act difficulty never re-scales past it |

---

## 8. ACT SCHEMA (DRAFT)

Lands in the `18` §3 schema addendum (as §3.8) when implemented — same pattern as the
`LoreEntry` draft in `20` §4.2.

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/ActData.json",
  "type": "object",
  "required": ["id", "titleKey", "order", "areaIds", "completion"],
  "properties": {
    "id":       { "type": "string", "pattern": "^ACT[0-9]{2}$" },
    "titleKey": { "type": "string", "$comment": "Loc.Key() — never raw text (17 §10)" },
    "order":    { "type": "integer", "minimum": 1 },
    "areaIds":  { "type": "array", "minItems": 1, "items": { "type": "string" } },
    "gateIn": {
      "type": "object",
      "properties": {
        "type": { "enum": ["None", "ActCompleted", "ExitReached"] },
        "refId": { "type": "string", "$comment": "ACT## for ActCompleted" }
      }
    },
    "completion": {
      "type": "object",
      "properties": {
        "type": { "enum": ["ExitReached", "BossKilled", "AreaCleared"] },
        "refId": { "type": "string", "$comment": "AR## or B## the condition refers to" }
      }
    },
    "unlocks": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "kind": { "enum": ["Exit", "Area", "Achievement", "EndgameTier"] },
          "refId": { "type": "string" }
        }
      }
    },
    "flavorKey": { "type": "string", "$comment": "optional act intro text (V0, 21 §13.1)" }
  }
}
```

**Validation rules (`18` §4):**

| Level | Rule |
|-------|------|
| L2 | every `areaIds[]` entry exists; every `completion.refId` exists |
| L4 | act id inside the owner's block (§2.2) — lint fails CI otherwise |
| L4 | act `order` values are contiguous per owner (no gaps/duplicates) |
| L4 | slice build accepts only ACT01–ACT03 (content counts, §11) |

---

## 9. ACCEPTANCE CRITERIA

| ID | Criterion |
|----|-----------|
| A1 | Every area belongs to exactly one act route (or is the hub / an endgame site) |
| A2 | Every `MapData.layout` value comes from the §3 registry |
| A3 | Slice clear times within `19` §6.3 bands (§5.3) |
| A4 | Boss arena doors lock on aggro, unlock on death; wipe resets deterministically (§3.4) |
| A5 | No hard level gate exists anywhere (T-3) |
| A6 | Act exits open only on their `completion` condition; state persists via `13` |
| A7 | ≥ 1 checkpoint per area; boss checkpoint outside the doors (G-3) |
| A8 | Mechanical act order (§2.3) matches narrative order (`21` §7.4) |
| A9 | DLC act ids come from the owner's block (§2.2) |
| A10 | Pacing rules P-1…P-4 verified in playtest; pacing numbers verified in `19` §8 sim |

---

## 10. TEST CASES

| # | Case | Expected |
|---|------|----------|
| T-ACT1 | Area id in two act routes | validation failure, names both acts |
| T-ACT2 | `layout: "open_world"` (unregistered) | L2 failure (`18` §4) |
| T-ACT3 | Slice build with `completion.type: BossKilled` on ACT01 | L4 failure — slice uses `ExitReached` (§2.3) |
| T-ACT4 | DLC file uses `ACT01` | rejected — owner block (§2.2, same pattern as T-LORE4) |
| T-ACT5 | Boss killed, save & reload at the arena exit | exit stays open, boss stays dead (`13` §4) |
| T-ACT6 | Wipe at B01 | respawn outside doors, boss full state, doors re-locked |
| T-ACT7 | Route with two breeders back-to-back (P-1 violated) | editor/lint warning names the route |
| T-ACT8 | `21` §7.4 reordered without `23` §2.3 change | A8 cross-check fails review |

---

## 11. CONTENT COUNTS FOR THE SLICE

| Content | Count | Ids |
|---------|-------|-----|
| Acts | **3** | ACT01–ACT03 |
| Areas (1 per act) | **3** | AR01–AR03 (`16` §1) |
| Hub | 0 in slice (post-slice AR04) | — |
| Layout keys used | 3 | `linear` (AR01), `rooms` (AR02), `arena_single` (AR03) |
| Gates | none (linear exits) | — |
| Checkpoints | ≥ 1 per area (3+) | — |

---

*Document maintained by development team. Created: 2026-11-14. Closes the act-mechanics
and layout-grammar gaps of `00_Index_and_Decision_Log.md` §4. Encounter mechanics:
`16`. Scene/look: `22`. Narrative order: `21` §7. Pacing numbers: `19`.*
