# CONTENT PIPELINE & MOD SDK
## Next-Generation ARPG Framework

> **Authority:** New spec — closes gap **B9** (mod SDK / hot-reload) in
> `00_Index_and_Decision_Log.md` §4 and provides the **schema addendum** for six content
> types referenced across `11`–`16` but missing from `05`. `05` remains the base schema
> document; this file's §3 **extends** it (same versioning rules, `05` §2).

---

## TABLE OF CONTENTS

1. [Content Pipeline Overview](#1-content-pipeline-overview)
2. [Directory Layout & Loading](#2-directory-layout--loading)
3. [Schema Addendum (extends 05)](#3-schema-addendum-extends-05)
4. [Validation Rules](#4-validation-rules)
5. [Hot-Reload](#5-hot-reload)
6. [Mod SDK](#6-mod-sdk)
7. [Save & Mod Interaction](#7-save--mod-interaction)
8. [Test Cases](#8-test-cases)

---

## 1. CONTENT PIPELINE OVERVIEW

```
JSON files  →  Schema validation (05 + §3 addendum)
            →  Cross-reference check (ids exist, no cycles)
            →  Content registry (immutable at runtime)
            →  Runtime consumers (combat core, AI, loot, UI)
```

| Principle | Rule |
|-----------|------|
| Single load point | `ContentLoader` is the only code that reads content files |
| Fail fast, fail loud | invalid content **refuses to load** with file+path+reason; never loads partially-valid data |
| Pure core | loader produces plain C# objects usable without Godot (`02` golden rule) |
| Determinism | content hash (`SHA-256` of sorted normalized JSON) is recorded in saves (`13` §3.2 `contentVersions`) |

---

## 2. DIRECTORY LAYOUT & LOADING

### 2.1 Layout (extends `01` §10.1)

```
Content/
├── Skills/       SKL001_Fireball.json … (active + support, `05` §3/§4)
├── Passives/     PNS001_….json        (`05` §6)
├── Monsters/     MON001_….json        (`05` §7)
├── BaseItems/    BASE001_….json       (§3.3 addendum)
├── Affixes/      AFX_….json           (§3.4 addendum)
├── Uniques/      UNI001_….json        (`14` §3.4)
├── LootTables/   LOT_….json, LTT_….json (§3.5 addendum)
├── Maps/         AR01_….json          (§3.6 addendum)
├── Triggers/     TRG_….json           (§3.1 addendum)
├── StatusEffects/STE_….json           (§3.2 addendum)
├── Achievements/ ACH_….json           (`16` §7)
└── MapModifiers/ MPD_….json           (`16` §4.2)
```

### 2.2 Load order & dependency resolution

```
1. Schemas (static)
2. StatusEffects, Triggers       (leaf types)
3. BaseItems, Affixes
4. Skills (may reference Triggers/StatusEffects)
5. Passives, Monsters            (may reference Skills, StatusEffects)
6. LootTables, MapModifiers, Achievements
7. Maps                          (may reference everything above)
8. Cross-reference pass          (every referenced id resolves)
```

Content ids are **globally unique**; a duplicate id is a hard error naming both files.

---

## 3. SCHEMA ADDENDUM (extends 05)

All schemas below follow `05` conventions: draft-07, `schemaVersion`/`contentVersion`,
`$id` under `https://rpg-framework.local/schemas/`.

### 3.1 TriggerData — `TRG###`

Runtime semantics live in `11` §8; this is the data half.

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/TriggerData.json",
  "type": "object",
  "required": ["id", "event", "effects"],
  "properties": {
    "id":      { "type": "string", "pattern": "^TRG[0-9]{3}$" },
    "event":   { "enum": ["OnHit", "OnCritical", "OnKill", "OnDamageTaken", "OnStart", "OnEnd"] },
    "chance":  { "type": "number", "minimum": 0, "maximum": 1, "default": 1 },
    "priority":{ "type": "integer", "minimum": 0, "default": 0 },
    "minIntervalSeconds": { "type": "number", "minimum": 0.1, "default": 0.1,
      "$comment": "self-trigger guard, D-C18" },
    "effects": {
      "type": "array", "minItems": 1, "maxItems": 10,
      "items": { "$ref": "Effect.json" }
    }
  }
}
```

**Effect** (shared sub-schema used by Trigger and StatusEffect):

```json
{
  "type": "object",
  "required": ["kind"],
  "properties": {
    "kind": { "enum": [
      "Damage", "ApplyStatus", "RemoveStatus", "Heal", "GrantResource",
      "Summon", "Move", "ModifyStat", "PlayFeedback" ] },
    "target":     { "enum": ["Self", "EventTarget", "Area"] },
    "statusId":   { "type": "string", "pattern": "^STE[0-9]{3}$" },
    "damageType": { "enum": ["Physical","Fire","Cold","Lightning","Acid","Chaos"] },
    "amount":     { "type": "number" },
    "stat":       { "type": "string" },
    "mode":       { "enum": ["Added","Increased","Reduced","More","Less"] },
    "radius":     { "type": "number", "minimum": 0 },
    "durationSeconds": { "type": "number", "minimum": 0 },
    "monsterId":  { "type": "string", "pattern": "^MON[0-9]{3}$" },
    "count":      { "type": "integer", "minimum": 1, "maximum": 10 }
  },
  "allOf": [
    { "if":   { "properties": { "kind": { "const": "ApplyStatus" } } },
      "then": { "required": ["statusId", "target"] } },
    { "if":   { "properties": { "kind": { "const": "Damage" } } },
      "then": { "required": ["damageType", "amount", "target"] } },
    { "if":   { "properties": { "kind": { "const": "Summon" } } },
      "then": { "required": ["monsterId", "count", "durationSeconds"] } }
  ]
}
```

### 3.2 StatusEffectData — `STE###`

One schema for DoTs, buffs, debuffs, CC — replaces the scattered fields in `07` §11.3
(fixes **X14**'s missing `doTDamage`/`doTDuration`).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/StatusEffectData.json",
  "type": "object",
  "required": ["id", "name", "category", "durationSeconds", "stacking"],
  "properties": {
    "id":   { "type": "string", "pattern": "^STE[0-9]{3}$" },
    "name": { "type": "string", "maxLength": 50 },
    "category": { "enum": ["DamageOverTime", "Buff", "Debuff", "CrowdControl"] },
    "damageType": { "enum": ["Physical","Fire","Cold","Lightning","Acid","Chaos"] },
    "baseDps":      { "type": "number", "minimum": 0 },
    "scalingStat":  { "enum": ["None","Strength","Dexterity","Intelligence"] },
    "durationSeconds": { "type": "number", "minimum": 0 },
    "tickPerSecond":   { "type": "number", "default": 60, "$comment": "D-C10" },
    "stacking": { "enum": ["Independent", "HighestOnly", "SingleRefresh"],
      "$comment": "D-C11: Poison/Bleed/Burn=Independent, Ignite=HighestOnly, CC=SingleRefresh" },
    "maxStacks":  { "type": "integer", "minimum": 1, "maximum": 20, "default": 1,
      "$comment": "D-C13 per-target cap 20" },
    "modifiers":  { "type": "array", "items": { "$ref": "Modifier.json" } },
    "onApplyEffects": { "type": "array", "items": { "$ref": "Effect.json" } },
    "isHidden":   { "type": "boolean", "default": false }
  },
  "allOf": [
    { "if":   { "properties": { "category": { "const": "DamageOverTime" } } },
      "then": { "required": ["damageType", "baseDps"] } }
  ]
}
```

**Slice StatusEffect content (10):** Poison, Bleed, Burn, Ignite, Freeze, Shock, Stun,
Slow (all in `11` §6.3 table) + 2 buffs (Warlord's Might, Aegis Shield — boss content
from `15` §7).

### 3.3 BaseItemData — `BASE###`

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/BaseItemData.json",
  "type": "object",
  "required": ["id", "name", "slot", "itemClass", "implicitModifiers", "affixTags"],
  "properties": {
    "id":   { "type": "string", "pattern": "^BASE[0-9]{3}$" },
    "name": { "type": "string", "maxLength": 50 },
    "slot": { "enum": ["MainHand","OffHand","Helm","Chest","Gloves","Boots",
                       "Amulet","RingLeft","RingRight","Quiver"],
      "$comment": "D-I03, 10 slots, no Boots duplicate (fixes X01)" },
    "itemClass": { "enum": ["Wand","Staff","Sword","Dagger","Bow","Shield",
                            "Helm","Chest","Gloves","Boots",
                            "Amulet","Ring","Quiver"] },
    "hands": { "enum": ["OneHand","TwoHand"], "default": "OneHand" },
    "implicitModifiers": { "type": "array", "maxItems": 3,
      "items": { "$ref": "Modifier.json" } },
    "affixTags":  { "type": "array", "items": { "type": "string" },
      "$comment": "gates affix pool eligibility, 14 §3.1" },
    "requirements": {
      "type": "object",
      "properties": {
        "level": { "type": "integer", "minimum": 1, "maximum": 80 },
        "strength":     { "type": "integer", "minimum": 0 },
        "dexterity":    { "type": "integer", "minimum": 0 },
        "intelligence": { "type": "integer", "minimum": 0 }
      }
    },
    "width": { "type": "integer", "minimum": 1, "maximum": 4 },
    "height":{ "type": "integer", "minimum": 1, "maximum": 4 }
  }
}
```

### 3.4 AffixData — `AFX###`

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/AffixData.json",
  "type": "object",
  "required": ["id", "slot", "modifier", "tiers", "weight"],
  "properties": {
    "id": { "type": "string", "pattern": "^AFX_[A-Z0-9_]+$" },
    "slot": { "enum": ["prefix", "suffix"] },
    "displayName": { "type": "string" },
    "modifier": {
      "type": "object",
      "required": ["type", "mode", "appliesTo"],
      "properties": {
        "type":   { "$ref": "Modifier.json#/definitions/type" },
        "mode":   { "enum": ["Added","Increased","Reduced","More","Less"],
                    "$comment": "D-C03, replaces increased/reduced booleans (fixes X10)" },
        "appliesTo": { "type": "string" }
      }
    },
    "tiers": {
      "type": "array", "minItems": 1, "maxItems": 10,
      "items": {
        "type": "object",
        "required": ["ilvl", "min", "max"],
        "properties": {
          "ilvl": { "type": "integer", "minimum": 1, "maximum": 80 },
          "min":  { "type": "number" },
          "max":  { "type": "number" }
        }
      }
    },
    "weight": { "type": "integer", "minimum": 1, "maximum": 1000 },
    "tags":   { "type": "array", "items": { "type": "string" } },
    "statGroup": { "type": "string",
      "$comment": "items may not roll two affixes of the same group (14 §2)" }
  }
}
```

### 3.5 LootTableData — `LOT###` (drops) / `LTT###` (spawns)

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/LootTableData.json",
  "type": "object",
  "required": ["id", "kind"],
  "properties": {
    "id": { "type": "string", "pattern": "^(LOT|LTT)_[A-Z0-9_]+$" },
    "kind": { "enum": ["Loot", "Spawn"] },
    "baseDropChance": { "type": "number", "minimum": 0, "maximum": 1,
      "$comment": "Loot only" },
    "rarityWeights": {
      "type": "object",
      "properties": {
        "Common": { "type": "integer", "minimum": 0 },
        "Magic":  { "type": "integer", "minimum": 0 },
        "Rare":   { "type": "integer", "minimum": 0 },
        "Unique": { "type": "integer", "minimum": 0 }
      },
      "$comment": "defaults per 14 §6.2: 600/300/95/5"
    },
    "entries": {
      "type": "array", "minItems": 1,
      "items": {
        "type": "object",
        "required": ["ref", "weight"],
        "properties": {
          "ref": { "type": "string",
            "$comment": "BASE###/UNI### for Loot; MON### for Spawn" },
          "weight": { "type": "integer", "minimum": 1 },
          "minCount": { "type": "integer", "minimum": 1, "default": 1 },
          "maxCount": { "type": "integer", "minimum": 1, "default": 1 },
          "minItemLevel": { "type": "integer", "minimum": 1, "maximum": 80 }
        }
      }
    },
    "bossGuarantees": {
      "type": "object",
      "$comment": "D-N05, 14 §6.3: unique=1, rare=3, magic=10",
      "properties": {
        "unique": { "type": "integer", "minimum": 0, "maximum": 5 },
        "rare":   { "type": "integer", "minimum": 0, "maximum": 20 },
        "magic":  { "type": "integer", "minimum": 0, "maximum": 50 }
      }
    }
  }
}
```

### 3.6 MapData — `AR##`

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/MapData.json",
  "type": "object",
  "required": ["id", "name", "kind", "recommendedLevel", "spawnBudget",
               "spawnTableId", "lootTableId"],
  "properties": {
    "id":   { "type": "string", "pattern": "^AR[0-9]{2}_[A-Z0-9_]+$" },
    "name": { "type": "string", "maxLength": 60 },
    "kind": { "enum": ["Campaign", "Dungeon", "EndgameMap"] },
    "recommendedLevel": { "type": "integer", "minimum": 1, "maximum": 80 },
    "tileset": { "type": "string" },
    "layout":  { "enum": ["linear", "rooms", "arena_single"] },
    "sizePreset": { "enum": ["Small", "Medium", "Large"] },
    "spawnBudget": { "type": "integer", "minimum": 1, "maximum": 500 },
    "spawnTableId": { "type": "string", "pattern": "^LTT_" },
    "lootTableId":  { "type": "string", "pattern": "^LOT_" },
    "mapModifiersAllowed": { "type": "boolean", "default": false },
    "maxMapModifiers":     { "type": "integer", "minimum": 0, "maximum": 5 },
    "mapModifiersApplyToBoss": { "type": "boolean", "default": true },
    "respawnPolicy": { "enum": ["OnEnter", "Never"], "default": "OnEnter" },
    "exits": { "type": "array",
      "items": {
        "type": "object",
        "required": ["to"],
        "properties": {
          "to":    { "type": "string", "pattern": "^AR[0-9]{2}_" },
          "gate":  { "enum": ["none", "bossAlive", "level"] },
          "requiresLevel": { "type": "integer", "minimum": 1, "maximum": 80 }
        }
      } },
    "bossId": { "type": "string", "pattern": "^B[0-9]{2}$" },
    "achievementIds": { "type": "array",
      "items": { "type": "string", "pattern": "^ACH[0-9]{3}$" } },
    "endgameTierBase": { "type": "integer", "minimum": 1, "maximum": 80,
      "$comment": "monsterLevel = endgameTierBase + (tier-1)*5, 16 §5.1; base = 20 for AR03 [X32 fixed: max was 4]" }
  }
}
```

---

## 4. VALIDATION RULES

### 4.1 Levels of validation

| Level | When | Checks | On failure |
|-------|------|--------|------------|
| **L1 Schema** | load time | JSON Schema draft-07 conformance (all §3 + `05`) | file rejected, error lists JSON pointer |
| **L2 Cross-ref** | load time | every referenced id exists (skill→trigger, monster→skill, map→loot/spawn/boss) | file rejected |
| **L3 Semantic** | load time | business rules below | file rejected (dev) / content disabled (mod, §6.4) |
| **L4 Lint** | CI (not runtime) | `15` §5.3 telegraph checklist, `12` §4.3 tree reachability, counts vs `D-N01` | build fails |

### 4.2 L3 semantic rules (content bug catchers)

1. IDs unique across the whole content set; prefix matches type (X01-style slot
   duplicates impossible — enum-validated).
2. `05`'s own examples must validate against their own schema (fixes **X05**: enum values
   in examples must exist).
3. Modifier `mode` ∈ the five D-C03 modes everywhere (fixes **X10**).
4. Skill tags ⊆ unified tag enum incl. `Attack`, `Spell` (fixes **X08**);
   `requiredTags: ["All"]` accepted only as exact wildcard (fixes **X12**).
5. StatusEffect `stacking` matches `11` §6.3 for known ailments (Poison must be
   `Independent`, Ignite `HighestOnly` — fixes the 3-way conflict permanently).
6. Affix `statGroup` uniqueness within a base's eligible pool.
7. Map `spawnBudget` ≥ cheapest monster cost; spawn table weights > 0.
8. Loot table guaranteed boss drops ≤ `bossGuarantees` sanity caps.
9. Passive tree: no orphan nodes, no cycles, ≥5 Alternative pairs in slice tree
   (`12` §4.3).
10. Achievement requirements reference existing events only.

---

## 5. HOT-RELOAD

### 5.1 Scope

| Reloads live (dev + mod testing) | Requires restart |
|----------------------------------|------------------|
| Numeric values on items/skills/monsters (damage, weights, durations) | Schema changes (code) |
| Tooltip-facing text | Passive tree graph rewire (allowed but warns) |
| Loot/spawn table weights | Anything changing C# interfaces |
| Map modifier values | |

### 5.2 Mechanism

```
FileWatcher (per content directory, debounced 500 ms)
  → re-validate changed file (L1–L3)
  → on success: swap into registry via immutable snapshot replace
  → notify subscribers (UI tooltips, HUD icons) — NOT mid-combat
  → on failure: keep old data, show dev console error (never crash)
```

- **Never swaps mid-tick.** Swaps are queued and applied at the next safe point
  (between combat ticks, `11` §8.4 budget rules).
- Hot-reload affects **live monsters/items only for future instances**; already-dropped
  item instances keep their rolled values (saves stay stable, `13` §2.3).
- Disabled in release builds except for active mods (§6).

---

## 6. MOD SDK

### 6.1 Design goals (`01` §10.3)

Data-only mods: **no code execution required** for content mods. Everything a mod can
ship is one of the §3 content types (plus achievements/map modifiers).

### 6.2 Mod package format

```
MyMod/
├── mod.json          // manifest
├── content/          // same layout as §2.1
│   ├── Skills/…
│   └── BaseItems/…
└── locale/           // post-slice
```

```json
{
  "id": "example-mod",
  "name": "Example Mod",
  "version": "1.2.0",
  "apiVersion": "1.0",
  "author": "…",
  "loadOrder": 100,
  "dependencies": [],
  "provides": ["SKL090", "BASE090"]
}
```

| Rule | Value |
|------|-------|
| `apiVersion` | must match the framework's supported mod API range; mismatch → mod refused with message |
| Load order | ascending `loadOrder`, then id; later mods may **override** base content by id |
| Namespaces | mod ids MUST be `MOD_`-prefixed for new content; overriding base ids allowed (that's the point) |
| Save safety | active mod list stored in saves (`13` §3.2) |

### 6.3 Load pipeline for mods

```
1. discover mods in user://mods/ and res://mods/
2. topological sort by dependencies (cycle → refuse all, name the cycle)
3. for each mod: L1–L3 validation of every file
4. cross-mod cross-reference pass
5. build final registry (base content + overrides + new content)
```

### 6.4 Failure policy (never crash the game)

| Failure | Response |
|---------|----------|
| Bad manifest / apiVersion mismatch | mod skipped, banner in main menu lists why |
| Single invalid file | that file's content skipped, warning collected; rest of mod loads |
| Missing cross-reference after override | base version kept, warning |
| Mod breaks a save's references | handled by `13` §4.3 tolerance table |

### 6.5 What mods CANNOT do (slice)

- Execute arbitrary code (no DLLs, no scripts) — **data only**.
- Change UI layout or add screens.
- Override C# systems, formulas, or schemas (`00` §2 values are framework constants).
- Touch another mod's files (only override-by-id at registry level).

This is the deliberate boundary: a mod can add 500 skills, it cannot change the damage
formula — which keeps `00`'s decision log authoritative even for modded games.

### 6.6 Hot-reload for mods

Mod folders are watched under the same rules as §5; replacing a mod's files in a running
game triggers re-validation + registry swap at the next safe point. A **new mod added at
runtime** requires returning to the main menu (registry rebuild) — slice limitation.

---

## 7. SAVE & MOD INTERACTION

| Concern | Rule |
|---------|------|
| Recorded | `activeMods[]` with versions in every save (`13` §3.2) |
| Missing mod on load | load succeeds; banner warns; affected content disabled per `13` §4.3 |
| Version changed | content-hash mismatch logged as warning only (data, not structure) |
| Mod removed items in inventory | items removed + `saveWarnings[]` (never crash) |

---

## 8. TEST CASES

| # | Case | Expected |
|---|------|----------|
| C1 | Valid content set loads | registry populated, content hash recorded |
| C2 | File with schema error | rejected, error contains file + JSON pointer, rest of game loads |
| C3 | Duplicate id in two files | hard error naming both files |
| C4 | `05` §5.2 example (fixed X05) | passes its own schema |
| C5 | Trigger with `event: "OnKill"` + effects | loads; runtime obeys `11` §8 ordering |
| C6 | StatusEffect `stacking` mismatch (Poison=HighestOnly) | L3 semantic error |
| C7 | Affix with `mode: "Increased"` vs legacy `increased: true` | new field accepted; legacy rejected with pointer to D-C03 |
| C8 | Map with `spawnBudget: 0` | L3 error (below cheapest monster) |
| C9 | Passive tree with an orphan node | L4 lint fails CI |
| C10 | Hot-reload: change Fireball damage | next safe point swap; old instances unaffected; no crash |
| C11 | Hot-reload with invalid JSON | old data kept, dev console error |
| C12 | Mod with bad dependency cycle | all involved mods refused, named in message |
| C13 | Mod overriding SKL001 | registry uses mod version; save with mod loads correctly |
| C14 | Save with mod absent on next boot | banner + tolerant load (`13` §4.3) |
| C15 | `apiVersion: "9.9"` | mod refused, clear message |
| C16 | Telegraph lint: 300 ms windup boss skill | L4 CI failure (`15` §5.3) |

---

*Document maintained by development team. Created: 2026-01-05. Closes gap B9 + provides
the schema addendum referenced by `11`–`16`. Extends `05_Data_Schema_Specification.md`.*
