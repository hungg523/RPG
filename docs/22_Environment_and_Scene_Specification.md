# ENVIRONMENT & SCENE SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** New spec — closes the gap *no environment / scene design document*
> in `00_Index_and_Decision_Log.md` §4. `01` §11 lists only style keywords
> (isometric, low-poly, clean UI); this document defines what each area **is**: tileset,
> palette, lighting, ambience, prop grammar, motif placement and combat readability.
> Consumes canon from `21` (area sheets §4.3, motif registry §13.2) and reads layout
> keys from `23` §3. Art *production* (pipeline, CI, asset sourcing) stays deferred
> (P3, `00` §4) — this file is the design intent art implements later.
> Scene keys are **data**: `MapData.tileset` (`16` §2.1) through the `18` pipeline.

---

## TABLE OF CONTENTS

1. [Purpose & Scope](#1-purpose--scope)
2. [Scene Model](#2-scene-model)
3. [Tileset & Palette Registry](#3-tileset--palette-registry)
4. [Lighting & Ambience](#4-lighting--ambience)
5. [Environmental Storytelling](#5-environmental-storytelling)
6. [Readability & Combat Presentation](#6-readability--combat-presentation)
7. [Scene Sheets](#7-scene-sheets)
8. [Global Weather & FX](#8-global-weather--fx)
9. [Camera & Constraints](#9-camera--constraints)
10. [Acceptance Criteria](#10-acceptance-criteria)
11. [Test Cases](#11-test-cases)

---

## 1. PURPOSE & SCOPE

Three jobs, in priority order:

1. **Readability first** — combat must be readable in one hand (`17` principle P1).
   Nothing in a scene may hide a telegraph, a spawn, or an exit.
2. **One world** — 44 Core areas + DLC regions must feel like the same continent:
   shared motif vocabulary (`21` §13.2), shared palette logic (§3), shared light rules (§4).
3. **Canon you can see** — every area's scene is the narrative sheet of `21` §4.3
   rendered in props and light; a scene may never contradict canon (rule S3).

### 1.1 Boundary (who owns what)

| Concern | Owner |
|---------|-------|
| Layout keys & geometry grammar | `23` §3 |
| Spawns, modifiers, tiers, transitions, achievements | `16` |
| Act flow, gates, pacing | `23` |
| Canon, motifs, area meaning | `21` |
| Camera & UI style | `01` §11, `17` |
| Telegraph **timing** | `15` §7 |
| Art production pipeline / asset CI | deferred P3 (`00` §4) |
| **Tileset, palette, lighting, ambience, props, storytelling placement, presentation colors** | **this document** |

---

## 2. SCENE MODEL

Every area is an authored Godot scene (`16` §2.2 — rooms/corridors, not procedural
geometry) composed of eight layers:

```
Scene (authored room/corridor)
├── L0  Terrain / base material ....... tileset (§3)
├── L1  Structure ..................... walls, gates, pillars — blocks movement + LOS
├── L2  Set dressing .................. props — mostly non-blocking décor (§6.3)
├── L3  Decals & residue .............. ash drifts, scorch, water stains — motif carriers (§5)
├── L4  Lighting ...................... key + practicals (§4)
├── L5  Ambience ...................... audio stems (§4.2)
├── L6  FX ............................ weather, embers, motes (§8)
└── L7  Readability layer ............. hazard overlays, telegraph ground (§6) — always top
```

**Layer rules:**

| # | Rule |
|---|------|
| L-1 | L7 is never occluded by L1–L6; combat-critical visuals render above weather and ambience FX |
| L-2 | L1 defines gameplay collision; L2 never blocks movement or LOS (no pathing surprises) |
| L-3 | L2/L3 never overlap a spawn point, an exit trigger, or a checkpoint (`16` §3.2/§6) |
| L-4 | The scene is **static data**: no runtime mutation of L0–L3 that could affect the combat sim (`11` §8.4 determinism). Cosmetic destruction is post-slice and must not change collision |

### 2.1 2D Isometric World Scale & Physics Collision Layers **[D-T10]**

Every Godot 4.2 area scene operates in **`Node2D` / `NavigationRegion2D` 2D isometric world space**:

| Parameter | Value | Notes |
|-----------|-------|-------|
| World scale | **`1.0 meter = 64 px`** | All distances in `05`/`15`/`16`/`18` (e.g., `8 m` spawn LOS = `512 px`) convert via `px = m × 64` |
| Player base move speed | **`4.0 m/s` (`256 px/s`)** | Matches `04` `Character.BaseMoveSpeed` and `12` §3.4 |
| Camera projection | Fixed 2:1 isometric projection | Scene geometry + navigation live in 2D metric plane |

To separate visual render order (`L0–L7` above) from Godot 2D physics simulation, all colliders use these **6 Physics Collision Layers**:

| Physics Layer | Identifier | Collides / Masks With | Used By |
|---------------|------------|-----------------------|---------|
| Layer 1 | `L1_WorldStatic` | Blocks `L2`, `L3`, `L4`, `L5` | L1 walls, gates, pillars, arena doors |
| Layer 2 | `L2_PlayerBody` | `L1_WorldStatic`, `L5_MonsterProjectile`, `L6_TriggerZone` | Player capsule (`CharacterBody2D`) |
| Layer 3 | `L3_MonsterBody` | `L1_WorldStatic`, `L3_MonsterBody` (soft separation), `L4_PlayerProjectile`, `L6_TriggerZone` | `MON###`, `B##`, `SB##` bodies |
| Layer 4 | `L4_PlayerProjectile` | `L1_WorldStatic`, `L3_MonsterBody` | Player projectile skills (`SKL001`, etc.) — ignores `L2` |
| Layer 5 | `L5_MonsterProjectile` | `L1_WorldStatic`, `L2_PlayerBody` | Enemy projectiles — ignores `L3` |
| Layer 6 | `L6_TriggerZone` | Overlaps `L2_PlayerBody` (and `L3_MonsterBody` for ground hazards) | Exits, checkpoints, aggro zones, `HZ_01–HZ_06` hazards (`Area2D`) |

---

## 3. TILESET & PALETTE REGISTRY

`tileset` is a data key on `MapData` (`16` §2.1). This registry assigns meaning;
new keys (DLC) append rows (rule C2 of `21`).

| Key | Used by | Base palette (value structure) | Accent / hazard | Signature material |
|-----|---------|-------------------------------|-----------------|--------------------|
| `fields` | AR01 | desaturated grey-brown ash, flat mid-values | ember orange | fused glass furrows |
| `glass` | AR05 | pale reflective sheet, hard glare | ember orange | unbroken glass dune |
| `crypt` | AR02 | cold blue-black stone, deep shadows | corruption green-black | black water |
| `ossuary` | AR07 | bone beige drowned in black water | corruption green-black | stacked bone + rosters |
| `keep` | AR03 | grey granite, banner faded red | ward cyan | banner cloth, ward light |
| `watch` | AR06 | soot black + furnace amber | ember orange | carved hymn walls |
| `hub` | AR04 | warm ochre interiors, lamplight | lamp gold | lit windows |
| `pass` | AR08 | rust-brown slope, spear silhouettes | rust red | standing spears |
| `caldera` | AR09 | glass floor lit from below | fire white-orange | crater glow |
| `mere` | AR10 | frozen blue, mid-splash | ice white | suspended water |
| `cliff` | AR11 | dark rock, ozone violet | lightning violet | static arcs |
| `fen` | AR12 | sickly green-brown, wet | acid lime | digesting water |
| `deep` | AR13 | lightless stone, impossible geometry | chaos magenta | breathing sinkhole |
| `road` | AR14 | folded asphalt/earth, doubled distance | dust grey | road milestones |

**Palette rules:**

| # | Rule |
|---|------|
| P-1 | Each tileset keeps a distinct **signature material** (last column) — an area may never borrow another's signature (identity check in playtest) |
| P-2 | Hazard accent (§6 color standard) is derived per tileset but must stay inside the **hostile color family** of §6.1 — it never drifts toward a friendly hue |
| P-3 | Faction tint: Choir sites run warm (amber), Warden sites run cold (iron grey), the Bound's keep keeps its faded banner red — tint is applied through L3/L4, never by recoloring L1 |
| P-4 | Value structure stays "dark mid, readable ground": walkable floor is always the brightest large surface in frame (readability §6) |

---

## 4. LIGHTING & AMBIENCE

### 4.1 Lighting

- **Global:** the Reach's sky never clears (`21` §3.3) — low ambient, high contrast;
  interiors (crypt, ossuary) drop to practical light pools only.
- **Practicals** (torches, vents, lamps) are storytelling objects (§5) — they mark
  *places*, never spawns or gameplay affordances.
- **Boss arenas:** even, generous key light — boss fights are read, not admired
  (`15` §7 telegraphs depend on it).
- **Resonance sites:** the plane itself is the light source (§7) — the wound glows,
  everything else falls away.

### 4.2 Ambience (audio stems — `01` §11.2 "map-specific ambience")

| Area | Ambience signature |
|------|--------------------|
| AR01 | wind over glass, distant crack-and-settle |
| AR02 | water drip, low hum, stone settle |
| AR03 | banner flap, ward hum (`21` motif: humming wards) |
| AR04 | lamp oil, voices behind doors — the only warm bed |
| AR05 | wind chimes of glass, wagon ruts creak |
| AR06 | vent roar underfoot, distant hymn (unintelligible) |
| AR07 | water lap, drip into water, silence between |
| AR08 | wind through spears — faint metal ring |
| Resonance sites | plane-flavored: fire crackle / absolute stillness / static / spore drift / sub-bass / settling earth |

Dynamic music (`01` §11.2) hands off at combat start; ambience never masks combat
audio cues (audio-critical sounds are mix-protected — production detail, P3).

---

## 5. ENVIRONMENTAL STORYTELLING

| # | Rule |
|---|------|
| **S1** | **No text.** Storytelling is props, decals and light (`20` §4.1 channel 5) — the environment never displays words |
| **S2** | Every area visibly places **≥ 1 motif** from `21` §13.2 (column in §7) |
| **S3** | **Canon-safe:** a scene may never depict what `21` denies (AR04 must be lit; AR06 must show the wagons; the AR08 gate must bear *two* closure times) |
| **S4** | Every act beat (`21` §7) that names a discovery gets an authored **vignette** — a small readable diorama placed on the main path (the Warden camp, the throne in water, the empty room with a lamp). Vignettes align with codex unlock events (`20` §4.2) so seeing = unlocking |
| **S5** | DLC regions append their own sheets and may add motif rows (`21` §13.2, rule C2) — they may never edit an existing sheet |

**Vignette grammar:** one focal prop + one residue layer (L3) + one light accent.
If a player can walk past it without noticing, it is not a vignette — move it to the
sightline of the main path (layout constraint: vignettes sit in breather rooms,
`23` §3.3).

---

## 6. READABILITY & COMBAT PRESENTATION

### 6.1 Color standard (design intent — tuned in playtest, update only this file)

| Element | Presentation | Never |
|---------|--------------|-------|
| Hostile ground / telegraphs | **red-orange family**, outline + translucent fill | never used by ambience FX |
| Player beneficial (heal, buff zones) | **green-cyan family** | never used by enemies |
| Interactable / loot / exit | **gold-white** | never competes with telegraphs |
| Ambience FX (embers, motes, weather) | tileset accent (§3), **outside** the telegraph hue | never red-orange fill shapes |

- Telegraph **timing/shape** belongs to `15` §7; this table owns **presentation**.
  A change to hues is a change to this file only (§10 E4).

### 6.2 Combat presentation rules

| # | Rule |
|---|------|
| R-1 | L7 renders above water, glass reflections and weather — a telegraph is never dimmed by scenery |
| R-2 | Ambient FX density may not reduce telegraph contrast (playtest check, T-SCENE4) |
| R-3 | Boss arenas keep ≥ 1 clear floor ring around the boss for telegraph reading (`15` §7) — no L1 pillars inside it |
| R-4 | Spawn pockets are visible from the path (players see packs form ≥ 8 m away, matching `16` §3.2) — no spawns from behind unreadable geometry |

### 6.3 Prop classes

| Class | Blocks movement | May sit on spawn/exit | Example |
|-------|-----------------|------------------------|---------|
| L1 structure | yes | no (geometry defines those zones) | walls, gates |
| L2 set dressing | **no** | no | crates, braziers, spears |
| L3 decal/residue | no | yes (flat, non-interactive) | ash drift, scorch |

### 6.4 Environmental Hazard Registry (`HZ_01`–`HZ_06`)

Static or boss-activated environmental hazards share one deterministic pipeline: a visible `L7` telegraph ground warning followed by an active `L6_TriggerZone` (`Area2D`) overlapping `L2_PlayerBody` on `combatTickRate` (`60 Hz`). Every hazard strictly follows §6.1 color rules:

| ID | Hazard Name | Primary Areas | Render / Physics Layers | Telegraph Windup | Mechanical Effect | Presentation Hue (§6.1) |
|----|-------------|---------------|-------------------------|------------------|-------------------|------------------------|
| `HZ_01` | **Ember Vent** | `AR05`, `AR06`, `AR09` | `L7` ground crack + `L6_TriggerZone` | `700 ms` radial crack glow before eruption | Applies Fire hit + `Ignite` (`STE001`, 4 s) or periodic `Burn` (`STE003`) while standing inside `3 m` vent | Hostile ember red-orange outline + translucent fill |
| `HZ_02` | **Black-Water Miasma** | `AR02`, `AR07`, `AR13` | `L7` pool perimeter + `L6_TriggerZone` | `600 ms` bubbling surface warning (`0 ms` for fixed room perimeter flood in `B03` Phase 2) | Applies Chaos DoT tick (`3 % MaxEHP/s`) and `Slow` (`STE008`, −20 % move speed while submerged) | Hostile violet-crimson border ripple over dark `L0` water |
| `HZ_03` | **Ward-Laser Pylon** | `AR03`, `AR11` | `L1_WorldStatic` pylon base + `L7` sweep telegraph + `L6_TriggerZone` | `650 ms` narrow target beam before active discharge | Sweeping Lightning beam dealing scaled Lightning damage + `Shock` (`STE006`, 2 s) | Hostile warning amber-red beam outline during windup → electric core |
| `HZ_04` | **Still-Frost Patch** | `AR10` | `L7` crystalline border + `L6_TriggerZone` | `750 ms` rime-creep expansion ring | Chills ground in `4 m` radius; deals Cold damage and builds toward `Freeze` (`STE005`) | Hostile frost-orange rim outline (`R-1`: never benign cyan) |
| `HZ_05` | **Digesting Fen Pool** | `AR12` | `L7` acid bubble boundary + `L6_TriggerZone` | `650 ms` cauldron surge ring | Applies stacking `Poison` (`STE002`, Chaos-aligned Acid/DoT pool) and reduces armour effectiveness | Hostile warning orange-acid ring perimeter |
| `HZ_06` | **Sundered Shear-Line** | `AR08`, `AR14` | `L7` fissure line + `L6_TriggerZone` | `700 ms` dust-tremor line telegraph (`1.5 m` width) | Physical ground shear inflicting heavy Physical hit + `Bleed` (`STE004`, 8 s) and brief `Stun` (`STE007`) on direct hit | Hostile deep red-orange fissure stroke |

---

## 7. SCENE SHEETS

Narrative purpose lives in `21` §4.3; this is its visual/aural translation.
DLC regions append rows (S5).

| ID | Area | Tileset | Light mood | Signature vignette (S4) | Motif placement (S2) |
|----|------|---------|------------|-------------------------|----------------------|
| AR01 | Ashen Fields | `fields` | ashfall dusk, flat | first furrow with a **hand reaching out of the ash** (M01 sightline) | ash that never settles — drift never stops falling |
| AR02 | Sunken Crypt | `crypt` | practical pools, black water | sealed stair + first Bone Guard round crossing the path | rosters & names — carved names above the waterline |
| AR03 | Warlord's Keep | `keep` | banners, ward cyan glow | watch post aimed at an **empty road** — the enemy that never came | humming wards + closed gates |
| AR04 | Hearthfall | `hub` | lamplight, warm interior | doorframes chalked with **names and door counts** | unlit windows — lit here, by hand |
| AR05 | The Glass March | `glass` | hard glare through ash | **warded wagon ruts heading east** (T5, `21` §7.4) | ash that never settles |
| AR06 | Cinderwatch | `watch` | furnace underglow, hymn walls | **the empty room with a lit lamp** (LRE019, the guest's room) | closed gates — burned open |
| AR07 | Drowned Ossuary | `ossuary` | reflections, single shaft | throne standing in water; **roster wall ending mid-name** | rosters & names |
| AR08 | Pass of Spears | `pass` | spear silhouettes, wind light | **the gate with two closure times scratched in iron** (§6.5) | closed gates + rosters |
| AR09 | Ashglass Caldera | `caldera` | lit from below | **shadows on the rim lean toward the center** (LRE022) | held breath |
| AR10 | Stillmere | `mere` | frozen noon | a splash that never lands | held breath |
| AR11 | Roarcliff | `cliff` | violet arcs, strobe | lightning still in the rock | humming wards (the strike that never grounded) |
| AR12 | Weeping Fen | `fen` | low green haze | something dissolving, halfway | ash — substitution allowed: *draining water* motif (append) |
| AR13 | Deepmouth | `deep` | lightless, breathing | ground that maps differently on return | held breath |
| AR14 | The Sundered Mile | `road` | doubled horizon | milestone 0 standing eleven miles from milestone 1 | rosters & names (the old mile-count) |

---

## 8. GLOBAL WEATHER & FX

| Layer | Rule |
|-------|------|
| Reach-wide | ash fall, constant, never settles (canon `21` §3.3 — it is a motif, not decoration); sky static |
| Per-area overlay | AR05 glass-wind glints; AR02/07 water ripple; AR06 ember updraft; AR08 spear-ring; AR04 lamp flicker |
| Resonance sites | plane FX per §3: embers / suspended droplets / static / spore drift / distortion ripples / road shimmer |
| Budget | qualitative: FX density must never reduce §6 contrast (T-SCENE4). Numeric budgets are art-production parameters (P3) |

---

## 9. CAMERA & CONSTRAINTS

| # | Constraint | Source |
|---|------------|--------|
| C-1 | Fixed isometric camera; scenes are dressed **for that angle** — silhouette legibility top-down | `01` §11.1, `17` |
| C-2 | Verticality is cosmetic only — no height-based gameplay in the slice (no jumping, no flying) | `16` §2.2 authored rooms |
| C-3 | Low-poly-friendly asset budget; performance targets belong to `02` (production) | `01` §11.1 |
| C-4 | Scenes are deterministic static data; decoration never enters the combat sim | `11` §8.4 |

---

## 10. ACCEPTANCE CRITERIA

| ID | Criterion |
|----|-----------|
| E1 | Every area has a scene sheet row (§7) — Core AR01–AR14 now, AR15–30 at W2, DLC rows with their drop |
| E2 | Every area uses a tileset key from the §3 registry (new key = registry row first) |
| E3 | Every area visibly places ≥ 1 §13.2 motif (S2) — verified in playtest |
| E4 | Telegraph/beneficial/interactable hues match §6.1 in all lighting conditions |
| E5 | No L2/L3 object overlaps a spawn point, exit trigger or checkpoint (L-3) |
| E6 | Every act-beat discovery has an authored vignette on the main path (S4) |
| E7 | Scenes contain zero text (S1) — all words come from `Loc.Key()` channels |
| E8 | A scene never depicts canon-denied content (S3) — canon review gate `20` §6.4 covers it |
| E9 | Resonance sites are visually one-per-plane distinguishable at a glance (§3 signature materials) |

---

## 11. TEST CASES

| # | Case | Expected |
|---|------|----------|
| T-SCENE1 | Area with no §7 sheet | lint/editor check fails, names the area id |
| T-SCENE2 | Tileset key not in §3 registry | content validation failure (`18` §4) |
| T-SCENE3 | Crate (L2) placed over an exit trigger | editor check fails; exit unreachable bug caught pre-merge |
| T-SCENE4 | Playtest under max ambient FX: telegraph still readable | pass — else density reduced (R-2) |
| T-SCENE5 | AR08 vignette check: gate shows two closure times | pass (S3, ties `21` §6.5) |
| T-SCENE6 | AR04 at night: windows lit; Cinderwatch: never dark | pass (P-3, S3) |
| T-SCENE7 | Boss arena floor ring free of L1 pillars | pass (R-3) |
| T-SCENE8 | DLC scene reuses `keep` signature material as its own identity | fail — P-1 (identity check) |

---

*Document maintained by development team. Created: 2026-11-14. Closes the environment/scene
gap of `00_Index_and_Decision_Log.md` §4. Layout grammar and act mechanics: `23`.
Canon/motifs: `21`. Art production pipeline: deferred P3.*
