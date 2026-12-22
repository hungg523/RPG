# CONTENT AUTHORING COOKBOOK
## Next-Generation ARPG Framework

> **Authority:** New doc — closes the gap *no content-creation how-to* in
> `00_Index_and_Decision_Log.md` §4. This is the recipe book: **step-by-step procedures
> for adding every content type** (skill, support, monster, boss, area, act, scene, item,
> affix, lore, achievement, modifier, DLC drop) with copy-ready JSON, id allocation and
> validation gates. It owns no rules: schemas come from `05` + `18` §3, counts from `00`
> D-N01, ids from `20` §2.3, canon from `21`. When a recipe and a schema disagree, the
> **schema wins** and this file gets fixed (`24` §9).
>
> Pipeline, loading, hot-reload, mod packaging: `18`. Validation levels L1–L4: `18` §4.

---

## TABLE OF CONTENTS

1. [Authoring Workflow](#1-authoring-workflow)
2. [Id Allocation Cheat Sheet](#2-id-allocation-cheat-sheet)
3. [Recipe R1 — Active Skill](#recipe-r1--active-skill)
4. [Recipe R2 — Support Gem](#recipe-r2--support-gem)
5. [Recipe R3 — Monster](#recipe-r3--monster)
6. [Recipe R4 — Boss](#recipe-r4--boss)
7. [Recipe R5 — Map / Area](#recipe-r5--map--area)
8. [Recipe R6 — Act](#recipe-r6--act)
9. [Recipe R7 — Scene (tileset, vignette, motif)](#recipe-r7--scene-tileset-vignette-motif)
10. [Recipe R8 — Base Item & Affix](#recipe-r8--base-item--affix)
11. [Recipe R9 — Unique Item](#recipe-r9--unique-item)
12. [Recipe R10 — Passive Node](#recipe-r10--passive-node)
13. [Recipe R11 — Lore Entry](#recipe-r11--lore-entry)
14. [Recipe R12 — Achievement](#recipe-r12--achievement)
15. [Recipe R13 — Map Modifier](#recipe-r13--map-modifier)
16. [Recipe R14 — Trigger / Status Effect](#recipe-r14--trigger--status-effect)
17. [Recipe R15 — DLC Data Drop](#recipe-r15--dlc-data-drop)
18. [Validation Gates & Common Failures](#18-validation-gates--common-failures)
19. [Content Count Ledger (slice)](#19-content-count-ledger-slice)

---

## 1. AUTHORING WORKFLOW

Every content addition follows the same six steps:

```
1. Check the spec   → which document defines this type? (§3–§17 below)
2. Allocate the id  → owner block in 20 §2.3, never reuse (24 N-9/N-11)
3. Write the file   → Content/<Folder>/<ID>_<Name>.json (18 §2.1)
4. Validate         → L1 schema → L2 cross-ref → L3 semantic (validator run)
5. Add strings      → every display string is a Loc.Key() with a locale entry (17 §10)
6. Register         → counts ledger (§19), 25 matrix row if a test is needed, L4 lint green
```

**Hard rules (from `24` §5):** no raw display text in JSON (K-12) · ids only from the
owner block (N-9) · DLC never edits Core files (K-13) · L4 lint must pass before merge
(K-11).

> **Note on example ids:** recipes below use ids *beyond* the slice counts
> (`SKL011`, `MON006`, `AR15`, `ACT04`, `BASE031`, `ACH014`) to show growth — within the
> slice build, counts stay exactly at D-N01 (ledger §19), so a slice-failing extra file
> is an L4 error by design. Author those examples at W2 / post-slice, or resize the
> example to a slice id.

Runtime directory layout (single immutable runtime truth loaded by `ContentCatalogLoader`, exported with Draft-07 schemas under `schemas/`; `Lore/` + `Acts/` are planned folders when those schemas land):

```
data/Skills/  Passives/  Monsters/  BaseItems/  Affixes/  Uniques/
data/LootTables/  Maps/  Triggers/  StatusEffects/  CraftingOrbs/
data/Achievements/  MapModifiers/  locales/{en,vi}.json  economy.json
```

Verify catalog changes in CI/locally with:

```bash
dotnet run --project src/Rpg.Simulator -c Release -- --validate --perf-probe --compare
```

---

## 2. ID ALLOCATION CHEAT SHEET

From `20` §2.3 (owner blocks first — DLC uses its own column). Types **not** in
`20` §2.3 allocate their owner block **on first use** under the same rule (line 103) —
claim it in the PR that first ships the id.

| Type | Pattern | Core | DLC 1 / 2 / 3 | Folder |
|------|---------|------|---------------|--------|
| Area / map | `AR##` | AR01–44 | AR45–59 / AR60–74 / AR75–89 | `Maps/` |
| Monster | `MON###` | MON001–099 | 100–149 / 150–199 / 200–249 | `Monsters/` |
| Boss | `B##` | B01–B19 | B20–39 / B40–59 / B60–79 | (referenced by `Maps/`) |
| Unique | `UNI###` | UNI001–199 | 200–299 / 300–399 / 400–499 | `Uniques/` |
| Lore entry | `LRE###` | LRE001–199 | 200–399 / 400–599 / +200 | `Lore/` |
| Achievement | `ACH###` | ACH001–099 | 100–199 / 200–299 / +100 | `Achievements/` |
| Act | `ACT##` | ACT01–09 | ACT10–14 / 15–19 / 20–24 | `Acts/` |
| Skill (active) | `SKL###` | block on first use | own block per owner | `Skills/` |
| Support | `SUP###` | block on first use | own block per owner | `Skills/` |
| Passive node | `PNS###` | block on first use | own block per owner | `Passives/` |
| Base item | `BASE###` | block on first use | own block per owner | `BaseItems/` |
| Affix | `AFX_##` | block on first use | own prefix per DLC | `Affixes/` |
| Trigger | `TRG###` | block on first use | own block per owner | `Triggers/` |
| Status effect | `STE###` | block on first use | own block per owner | `StatusEffects/` |
| Map modifier | `MPD##` | block on first use | own block per owner | `MapModifiers/` |
| Loot/spawn table | `LOT_##` / `LTT_##` | own suffix space | own suffix space | `LootTables/` |
| Tileset key | word key | see `22` §3 (14 keys) | **append rows** to `22` §3 | (scene data) |
| Layout key | word key | see `23` §3.1 (5 keys) | **append rows** to `23` §3.1 | (MapData.layout) |

> Reserve before use: claim the next free id in the PR that first mentions it (a story
> thread or a plan row is enough — `21` §7.5 does this for bosses).

---

## RECIPE R1 — ACTIVE SKILL

**Spec:** `05` §3 (schema) · `07` (execution & supports) · canon fiction for flavor: `21` §2.5 (fallglass shard). **Counts:** 10 in slice (D-N01).

1. Pick the next `SKL###` (§2). File: `Content/Skills/SKL011_*.json`.
2. Decide tags first — tags drive support compatibility (D-T08: `Attack`/`Spell` are
   tags; `requiredTags: ["All"]` means wildcard).
3. Write JSON (required: `id`, `name`, `baseDamage`, `tags`, `cooldown`,
   `resourceCost`, `targeting`):

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/SkillData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "id": "SKL011",
  "name": "loc.skill.skl011.name",
  "description": "loc.skill.skl011.desc",
  "tags": ["Fire", "Area", "DoT", "Spell"],
  "requiredLevel": 1,
  "baseDamage": 42,
  "damageType": "Fire",
  "resourceCost": 18,
  "resourceType": "Mana",
  "cooldown": 2.0,
  "castTime": 0.6,
  "targeting": "AoECircle",
  "areaOfEffect": 3.5,
  "effects": [
    { "kind": "Damage", "target": "Area", "damageType": "Fire", "amount": 42 },
    { "kind": "ApplyStatus", "target": "Area", "statusId": "STE001", "durationSeconds": 4 }
  ],
  "supportedModifiers": ["Damage", "ResourceCost", "Cooldown"]
}
```

4. **Gates:** L1 (enum values only — `targeting` uses `AoECircle`, not `AoE` per D-T08);
   L2 (`STE001` must exist, R14); L3 — DoT skills must reference a StatusEffect whose
   stacking matches D-C11 (Poison → independent, Ignite → highest only, C6);
   telegraph lint: castTime/windup ≥ 400 ms if expected damage > 10 % of player EHP (C16).
5. Add locale entries for both keys; tooltip DPS must reproduce `07` §10 math (test U8).

**Checklist:** ✅ id in Core block ✅ `Spell`/`Attack` tag present ✅ all strings are
`Loc.Key()` ✅ effects use `kind/target/damageType/amount` (not the pre-X14 field names)
✅ validator L1–L3 green ✅ count ledger +1 (§19).

---

## RECIPE R2 — SUPPORT GEM

**Spec:** `05` §4 · `07` §4–§5. **Counts:** 12 (D-N01, names per D-N02).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/SupportData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "id": "SUP013",
  "name": "loc.support.sup013.name",
  "description": "loc.support.sup013.desc",
  "requiredTags": ["DoT"],
  "excludedTags": ["Summon"],
  "modifiers": [
    { "type": "DamageOverTime", "mode": "Increased", "value": 0.20, "appliesTo": "Damage" }
  ]
}
```

**Gates:** L1; L3 — `mode` must be one of `Added/Increased/Reduced/More/Less` (D-C03,
X10); a support named "Increased X" must use mode `Increased` (never `More` — X11);
`DamageOverTime` value lands in the shared D-C20 group, `DamageOverTimeMultiplier` in the
per-type D-C19 group (they must not collide — T18 proves it). Wildcard `requiredTags:
["All"]` is legal and must pass compatibility (D-T08, X12, test U7).

---

## RECIPE R3 — MONSTER

**Spec:** `05` §7 · AI behavior `15` §3–§5 · scaling `19` §3.3. **Counts:** 5 (D-N01).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/MonsterData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "id": "MON006",
  "name": "loc.monster.mon006.name",
  "type": "Normal",
  "health": 260,
  "maxHealth": 260,
  "baseDamage": 14,
  "attackSpeed": 1.1,
  "resistance": { "physical": 0, "fire": 20, "cold": 0, "lightning": 0, "acid": 0, "chaos": 0 },
  "aggression": 60,
  "aiBehavior": "Aggressive",
  "skills": ["SKL001"]
}
```

**Gates:** L1; L2 (`skills[]` exist); L3 — resistance values inside D-C07 enemy envelope
[−50, +75] before buffs; AI telegraphs per `15` §5.3 (lint A14/C16); XP/HP follow
`19` §3.3 scaling (B19 TTK invariance ±30 % at lv 1/10/40/80). Monster must have a
bestiary `LoreEntry` (L4 lint T-LORE1) — author the R11 entry in the same PR.

**Lore pairing (T-LORE1):** every `MON###` needs an `LRE###` with
`unlock.event: "MonsterKilled"`.

---

## RECIPE R4 — BOSS

**Spec:** `15` §7 (phases, telegraphs, loot) · story spec `21` §14 (intros, phases-as-
narrative) · stats target D-N04 · drop D-N05.

Bosses are `type: "Boss"` monsters **plus** narrative rows — three artifacts in one PR:

1. **Monster JSON** (as R3, `type: "Boss"`): B01 → `MON099` reserved as the boss body
   (or a dedicated boss field per `15` §7 — follow the `15` §7 schema when authored).
2. **Narrative spec row** in `21` §14 (or §7.5 seed for future bosses): intro
   (`introKey`, voice V5), phases-as-narrative, death/world-state, drop affinity.
3. **Lore entry** `kind: "Boss"` with `introKey` + `unlock.event: "BossAggro"` (X37 fix,
   `20` §4.2) and codex `bodyKey` budget 25–50 words.

```json
{
  "id": "LRE025",
  "kind": "Boss",
  "name": "loc.lore.lre025.name",
  "bodyKey": "loc.lore.lre025.body",
  "introKey": "loc.lore.lre025.intro",
  "unlock": { "event": "BossAggro", "refId": "B01" },
  "maxWords": 50
}
```

**Gates:** phase thresholds per D-N04 for the slice boss (100–67 / 66–33 / 33–0) —
`06B` gives campaign bosses 1–2 phases and endgame bosses 3 (B02/B03 = 2, B01 = 3);
telegraph ≥ 400 ms windup for skills > 10 % player EHP (A14); phase-3 ultimate exactly
per D-N04 (100 % outgoing damage, immune except 5 s vulnerable windows — A9–A11);
loot: `bossGuarantees` = `unique: 1, rare: 3, skillGem: 1` (D-N05; zero currency, `18` §3.5); arena contract
`23` §3.4 (doors lock on `BossAggro`, checkpoint outside, clear floor ring).

---

## RECIPE R5 — MAP / AREA

**Spec:** `16` §2 (MapData), §3 (spawns), §4 (modifiers) · `23` (layout, gates,
pacing) · `22` (look) · `21` §4.3 (narrative sheet).

1. Pick the next `AR##` (§2) — reserve it in `21` §4 region registry first (canon gate).
2. Choose a **layout key** from `23` §3.1 and a **tileset key** from `22` §3 — both must
   already exist (new key = registry row first: `23` L2 failure / `22` E2 otherwise).
3. Write `MapData`:

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/MapData.json",
  "id": "AR15",
  "name": "loc.map.ar15.name",
  "kind": "Campaign",
  "recommendedLevel": 12,
  "tileset": "watch",
  "layout": "rooms",
  "sizePreset": "Medium",
  "spawnBudget": 60,
  "spawnTableId": "LTT_AR15",
  "lootTableId": "LOT_AR15",
  "mapModifiersAllowed": false,
  "maxMapModifiers": 5,
  "exits": [ { "to": "AR16", "gate": "none" } ],
  "achievementIds": ["ACH015"],
  "respawnPolicy": "OnEnter"
}
```

4. Ship the companions in the same PR:
   - **spawn + loot tables** (`LTT_AR15` / `LOT_AR15`, R14-ish — schema `18` §3.5)
   - **act membership** in `ActData.areaIds[]` (`23` R6 — an area belongs to exactly
     one route, A1)
   - **scene sheet row** in `22` §7 (E1) — tileset, light mood, signature vignette, motif
   - **narrative sheet** in `21` §4.3/§4.4 (canon, S3)
   - **area intro lore** `kind: "Area"` with `unlock.event: "AreaEntered"`
5. **Gates:** L1/L2/L3; layout key registered (T-ACT2); spawn budget ≥ cheapest monster
   (C8); ≥ 1 spawn zone, ≥ 1 exit, ≥ 1 checkpoint (`16` §2.2); spawn pockets visible
   ≥ 8 m (`16` §3.2, `22` R-4); no L2/L3 prop over spawn/exit/checkpoint (`22` L-3,
   T-SCENE3); pacing P-1…P-4 (`23` §5); modifiers only if `mapModifiersAllowed: true`.

---

## RECIPE R6 — ACT

**Spec:** `23` (model, gates, schema §8) · narrative order `21` §7.4 — both must agree
(A8).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/ActData.json",
  "id": "ACT04",
  "titleKey": "loc.act.act04.title",
  "order": 4,
  "areaIds": ["AR10", "AR11"],
  "gateIn":   { "type": "ActCompleted", "refId": "ACT03" },
  "completion": { "type": "BossKilled", "refId": "B04" },
  "unlocks": [
    { "kind": "Achievement", "refId": "ACH013" },
    { "kind": "Area",        "refId": "AR12" }
  ]
}
```

**Gates:** L4 — id inside owner block (T-ACT4), `order` contiguous per owner, slice
build accepts only ACT01–ACT03 (T-ACT3); every `areaIds[]`/`completion.refId` exists
(L2); no hard level gate anywhere (T-3); order matches `21` §7.4 (A8, T-ACT8).

---

## RECIPE R7 — SCENE (tileset, vignette, motif)

**Spec:** `22` (all of it). A scene is authored in Godot, but its **design intent is
data you register in docs first**:

1. **Tileset:** reuse a key from `22` §3, or append a registry row (new DLC key — rule
   C2, never edit existing rows). One **signature material** per key (P-1) — an area may
   never borrow another's signature (T-SCENE8).
2. **Scene sheet row** in `22` §7: light mood, signature vignette (S4 — one focal prop +
   one residue layer + one light accent, on the sightline of the main path), motif from
   `21` §13.2 (≥ 1 per area, S2).
3. **Canon check (S3):** the scene may not depict what `21` denies (AR04 lit, AR06 wagons,
   AR08 two closure times — T-SCENE5).
4. **Readability:** hostile hues red-orange, benign green-cyan, interactables gold-white,
   ambience FX outside the telegraph hue (§6.1, E4/T-SCENE4); zero text in the scene
   (S1, E7) — all words via `Loc.Key()`.

**Gates:** E1–E9; L4 lint `T-SCENE1` (sheet exists), `T-SCENE2` (tileset registered).

---

## RECIPE R8 — BASE ITEM & AFFIX

**Spec:** `05` §5 · `18` §3.3–3.4 · `14` (affix pools, tiers, stat groups).
**Counts:** 30 bases = 6 weapon + 24 armor/jewelry (D-I04).

**Base item:**

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/BaseItemData.json",
  "id": "BASE031",
  "name": "loc.base.base031.name",
  "slot": "Chest",
  "itemClass": "Chest",
  "armour": 180,
  "requirements": { "level": 14, "strength": 40 },
  "implicitModifiers": [
    { "id": "IMP_BASE031_01", "type": "Health", "mode": "Added", "appliesTo": "Health", "value": 30 }
  ],
  "affixTags": ["Chest", "Armour", "Strength", "Defensive"],
  "width": 2,
  "height": 3
}
```

**Affix:**

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/AffixData.json",
  "id": "AFX_FIRE_RESIST",
  "slot": "suffix",
  "displayName": "loc.afx.fire_resist.name",
  "scope": "Global",
  "modifier": { "type": "FireResistance", "mode": "Added", "appliesTo": "Resistance" },
  "tiers": [
    { "ilvl": 1,  "min": 6,  "max": 10 },
    { "ilvl": 15, "min": 11, "max": 16 },
    { "ilvl": 35, "min": 17, "max": 23 },
    { "ilvl": 60, "min": 24, "max": 30 }
  ],
  "weight": 400,
  "tags": ["Defensive"],
  "statGroup": "ElementalResistance"
}
```

**Gates:** L1 (`type` must be in the Modifier enum — never invent types, X05); L3 —
`statGroup` exclusivity (no two same-group affixes on one item, I3); affix counts per
D-I01: Common 2P+1S (T4), Magic 3P+1S (T3–T4), Rare 2P+2S (T1–T2) (I1/I2 — never the old "Rare 5"); ilvl
tier bounds (I4); naming per D-I02 (`14` §4): `[Highest Prefix] + Base + [Highest Suffix]` (I8); equip
requirements level + attributes only, classless (D-I03).

---

## RECIPE R9 — UNIQUE ITEM

**Spec:** `14` §3.4 · `18` §3.12 · flavor text canon: `21` (UNI001–006 written) · boss drop
affinities `21` §14.4.

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/UniqueItemData.json",
  "id": "UNI007",
  "name": "loc.uni.uni007.name",
  "baseItemId": "BASE031",
  "requiredItemLevel": 45,
  "uniqueEffects": [
    { "id": "UE_UNI007_01", "type": "Health", "mode": "Added", "appliesTo": "Health", "value": 90 },
    { "id": "UE_UNI007_02", "type": "DamageOverTime", "mode": "More", "appliesTo": "All", "value": 0.25 }
  ],
  "flavorText": "loc.uni.uni007.flavor",
  "dropRestriction": { "kind": "Boss", "refId": "B05" }
}
```

**Gates:** L1/L2 (base exists); L3 — uniques **ignore** the affix generator entirely
(no prefixes/suffixes rollable, `14` §3.4); `requiredItemLevel` ≤ 80; flavor ≤ budget
and behind `Loc.Key()` (never raw text); if the unique is a boss drop affinity, its row
must exist in `21` §14.4/§10 (narrative consistency review).

---

## RECIPE R10 — PASSIVE NODE

**Spec:** `05` §6 · tree rules `12` §4 · reachability lint `18` §4 (C9).
**Counts:** 40 nodes, ≥ 5 Alternative pairs (D-P01/D-P02, D-N01).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/PassiveNodeData.json",
  "id": "PNS041",
  "name": "loc.passive.pns041.name",
  "description": "loc.passive.pns041.desc",
  "prerequisite": "Linked",
  "prerequisiteNodeId": "PNS001",
  "modifiers": [
    { "id": "MOD_PNS041_01", "type": "Health", "mode": "Increased", "appliesTo": "Health", "value": 0.08 }
  ],
  "isKeystone": false
}
```

**Gates:** L1; L4 — no orphan nodes (C9), tree reachable from start; Alternative pairs
need **both** sides listed (`alternativeNodes`); total count 40 (L4 vs D-N01);
keystones change mechanics → require a `00`-level note if they alter a formula (K-1).

---

## RECIPE R11 — LORE ENTRY

**Spec:** `20` §4 (channels, budgets) · `18` §3.7 (`LoreEntry` schema) · canon `21` (content must not contradict).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/LoreEntry.json",
  "id": "LRE026",
  "kind": "Monster",
  "name": "loc.lore.lre026.name",
  "bodyKey": "loc.lore.lre026.body",
  "unlock": { "event": "MonsterKilled", "refId": "MON006" },
  "maxWords": 80
}
```

**Kind budgets (`20` §8):** Codex/Bestiary ≤ 80 · Boss body 25–50 · LoreFragment 40–80 ·
Area · Tip short. **Gates:** L2 (`refId` exists — T-LORE3); word budget lint (T-LORE2);
id inside Core block from DLC → rejected (T-LORE4); every MON/AR/B referenced by content
has its entry (T-LORE1); no trademarked proper nouns (T-LORE7); voice/motif rules if
voice-tagged (`21` §13, D1–D6, T-CANON6/7). Unlock events allowed: `AreaEntered`,
`BossAggro`, `MonsterKilled`, `BossKilled`, `ItemFound`, `Manual` (X37).

---

## RECIPE R12 — ACHIEVEMENT

**Spec:** `16` §7 · schema `18` §3.9 · names follow `20` §6.3 style.

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/AchievementData.json",
  "id": "ACH014",
  "nameKey": "loc.ach.ach014.name",
  "descriptionKey": "loc.ach.ach014.desc",
  "category": "Endgame",
  "hidden": false,
  "requirements": [
    { "event": "AreaCleared", "refId": "AR03", "count": 10, "modifiers": 5 }
  ],
  "rewardTextKey": "loc.ach.ach014.reward"
}
```

**Rules (`16` §7.3):** unlock exactly once (W9); event-driven, never polled; evaluated
after the event completes within the tick budget (D-C18); missing ids in old saves
ignored (W11, `13` §4.3). **Counts:** slice ships 12 (W10, `10` §8). Requirements AND
together.

---

## RECIPE R13 — MAP MODIFIER

**Spec:** `16` §4 · schema `18` §3.10. **Slice catalog:** MPD01–05 (§4.2). Max 5 per instance (D-…/`01`
§9.2); stacking is **sum-into-one-group, apply once** — modifiers never choose their own
stacking (W5).

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/MapModifierData.json",
  "id": "MPD06",
  "nameKey": "loc.mpd.mpd06.name",
  "scope": "monster",
  "modifier": { "type": "AttackSpeed", "mode": "Increased", "value": 0.15 },
  "weight": 100,
  "requiresMapFlag": "mapModifiersAllowed"
}
```

**Gates:** L1; eligibility — only areas with `mapModifiersAllowed: true` (slice: AR02,
AR03); player-side modifiers restore on exit (W6); monster-side include the boss unless
`mapModifiersApplyToBoss: false` (`16` §4.3); new modifier → count check vs `10` §8
("5+ modifiers").

---

## RECIPE R14 — TRIGGER / STATUS EFFECT

**Spec:** runtime `11` §8 · data `18` §3.1–3.2 · shared Effect sub-schema (`18` §3.1).

**Trigger (event → effects):**

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/TriggerData.json",
  "id": "TRG001",
  "event": "OnCritical",
  "chance": 0.25,
  "priority": 0,
  "minIntervalSeconds": 0.5,
  "effects": [
    { "kind": "ApplyStatus", "target": "EventTarget", "statusId": "STE001", "durationSeconds": 3 }
  ]
}
```

**Gates:** L1; L3 — `minIntervalSeconds` ≥ 0.1 (self-trigger guard, D-C18); total trigger
load respects event budget 1000/tick & depth 10 (T15/T16); `chance` ∈ [0,1].

**StatusEffect (the DoT/ailment half):**

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/StatusEffectData.json",
  "id": "STE001",
  "name": "loc.ste.ste001.name",
  "category": "DamageOverTime",
  "damageType": "Fire",
  "baseDps": 0,
  "durationSeconds": 4.0,
  "tickPerSecond": 60,
  "stacking": "HighestOnly"
}
```

**Gates (the big three):** `stacking` must match D-C11 for the ailment — Poison/Bleed/
Burn = `Independent`, Ignite = `HighestOnly`, Freeze/Shock/Stun = `SingleRefresh` (C6 is
a hard L3 error); `tickPerSecond` = 60 (D-C10); hit-derived ailments set `baseDps: 0` and compute DoT DPS dynamically from `HitDamageBase` per D-C19 (never stored as a free-standing pre-multiplied number once applied, D-C12, T20), while base-DoT skills (`STE003` Burn) set `baseDps > 0`.

---

## RECIPE R15 — DLC DATA DROP

**Spec:** D-G05 · `18` §6 (mod SDK, load order, validation) · `20` §2.3 (id blocks) ·
canon `21` §11 (DLC playbook).

1. **Claim a thread first:** a DLC drop answers/arms a thread from `21` §9 (T2 → DLC1
   *Ashes Below*, T3/T5/T10 → DLC3 …). Thread status update = append-only in `21`.
2. **Ids from your block only** (§2): DLC1 AR45–59, LRE200–349, … Using a Core id is
   rejected (T-LORE4, T-ACT4).
3. **New content types need registry rows appended:** tileset (`22` §3), layout key
   (`23` §3.1), motif rows (`21` §13.2) — **append, never edit** (rule C2).
4. **Ship as data:** JSON files + locale strings + optional Godot scenes. Never modify
   `00`, schemas (`05`/`18`), combat formulas (`06A`/`11`) or Core files (K-13).
5. **Validate as a mod:** L1–L3 over every file on load (`18` §6.4); a bad file disables
   **only that file**, the rest of the game loads (C1/C2).
6. **Saves:** install/uninstall keeps saves loadable — unknown ids are ignored or content
   skipped (T-LORE5, `13` §4.3, S10); content hash recorded (`18` §1, `13` §3.2).
7. **Narrative gate:** new text reviewed against `21` canon (T-CANON1–7); DLC may add
   canon, never contradict or rewrite it (D-G05, `21` rule C1).

**DLC checklist:** ✅ thread claimed ✅ owner-block ids ✅ registry rows appended ✅ no
Core/schema edits ✅ L1–L3 green as standalone drop ✅ save survives install/uninstall ✅
canon review ✅ `00` version row only if a *process* parameter changed (rare — if you
needed one, stop: it's not a data-only drop).

---

## 18. VALIDATION GATES & COMMON FAILURES

| Level | Runs where | Catches | On failure |
|-------|-----------|---------|------------|
| L1 Schema | load / CI | wrong field, bad enum, missing required, bad id pattern | file rejected + JSON pointer |
| L2 Cross-ref | load / CI | referenced id doesn't exist | file rejected, names the id |
| L3 Semantic | load (dev) | business rules (C6 stacking, C8 budget, stat-group dupes) | rejected (dev) / disabled (mod) |
| L4 Lint | **CI** | counts vs D-N01, orphan nodes C9, telegraph C16, scene sheet T-SCENE1, act order | **build fails** |

**Top authoring failures seen in review (mirror of `00` §3):**

| Symptom | Cause | Prevention |
|---------|-------|------------|
| Example fails its own schema | fields invented from memory (X05/X14) | copy the schema's `required` + enums, run validator before commit |
| Support named "Increased" does More | mode/name drift (X11) | name ↔ mode rule, review |
| DoT stacking wrong | `stacking` not matching D-C11 (C6) | table in R14 |
| Count lint fails | content added beyond/below D-N01 | update §19 ledger; slice counts are fixed |
| "Rare 5 affixes" | old GDD value (D-I01) | 3/4/4 only |
| Raw display text in JSON | skipped `Loc.Key()` (K-12) | T-LORE6 |
| DLC used Core id | wrong block (§2) | T-LORE4/T-ACT4 |
| Area without lore/scene/act row | single-artifact PR | R5 companion list |
| Duplicate id across files | copy-paste (C3) | validator hard error names both files |

---

## 19. CONTENT COUNT LEDGER (SLICE)

Authoritative counts: `00` D-N01 (+ D-I04, `16` §8, `23` §11). L4 lint verifies this
table automatically when CI lands (P3). Update in the same PR as any content addition.

| Content type | Required | Ids (slice) | Added | Running total | Status |
|--------------|----------|-------------|-------|---------------|--------|
| Active skills | 10 | SKL001–010 | | 10 / 10 | baseline (`01` §10) |
| Supports | 12 | SUP001–012 | | 12 / 12 | baseline |
| Passive nodes | 40 (+≥5 Alt pairs) | PNS… | | 40 / 40 | baseline |
| Items (bases) | 30 (6 weapon + 24 other) | BASE… | | 30 / 30 | baseline (D-I04) |
| Monsters | 5 | MON001–005 | | 5 / 5 | baseline |
| Bosses | 1 (3 phases, 5000 HP) | B01 | | 1 / 1 | baseline (D-N04) |
| Areas | 3 | AR01–AR03 | | 3 / 3 | baseline (`16` §1) |
| Acts | 3 | ACT01–ACT03 | | 3 / 3 | baseline (`23` §11) |
| Map modifiers | ≥5 | MPD01–05 | | 5 / 5 | baseline (`16` §4.2) |
| Achievements | ≥10 | ACH001–012 | | 12 / 12 | baseline (`16` §7.2) |
| Lore entries | every MON/AR/B needs one | LRE… | | per T-LORE1 lint | grows with content |
| Status effects | as needed by 10 skills | STE… | | per skill | grows with content |

**How to add a row:** increment *Added*, recompute *Running total*, keep *Status* as
`on target` (total = required) or `over/under` — L4 fails CI when the slice build is off
target, because acceptance `10` §12 counts from this ledger.

---

*Document maintained by development team. Created: 2026-11-14. Closes the content-authoring
gap of `00_Index_and_Decision_Log.md` §4. Schemas: `05` + `18` §3 (authoritative — this
file's JSON is illustrative). Pipeline & validation: `18`. Ids: `20` §2.3. Canon: `21`.
Handbook: `24`. Traceability: `25`.*
