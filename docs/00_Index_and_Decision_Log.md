# DOCUMENT INDEX & DECISION LOG
## Next-Generation ARPG Framework

> **Source of truth:** This file is authoritative for (a) the document set and (b) all
> cross-cutting design parameters. If any other document disagrees with this file,
> **this file wins** until it is updated. Per-domain detail lives in the referenced spec;
> this file only records the *chosen value*.

---

## 1. DOCUMENT INDEX

### 1.1 Existing specifications

| # | File | Role | Status |
|---|------|------|--------|
| 01 | `01_Game_Design_Document.md` | Vision, systems overview, content lists | ✅ current (X25–X28 fixed) |
| 02 | `02_Technical_Design_Document.md` | Tech stack, layers, component code sketches | ✅ current (X15–X18 fixed) |
| 03 | `03_Runtime_Architecture.md` | Interfaces, thread/memory model, runtime config | ✅ current (X17–X19 fixed) |
| 04 | `04_Domain_Model.md` | DDD entities / value objects / aggregates / events | ✅ current (X01–X04 fixed) |
| 05 | `05_Data_Schema_Specification.md` | JSON Schemas (Skill, Support, Item, Passive, Monster, Modifier) | ✅ current (X05–X10 fixed) |
| 06A | `06A_Combat_Calculation_Specification.md` | **FINAL** combat math decisions | ✅ authoritative for combat (X20–X22 fixed) |
| 06B | `06B_Comprehensive_Mechanics_Analysis.md` | Research: PoE / Grim Dawn / Last Epoch comparison | 📚 research notes (non-authoritative, X23 fixed) |
| 07 | `07_Skill_Gem_Execution_Specification.md` | Active + support gem composition, execution flow, triggers | ✅ current (X11–X14, X16 fixed) |
| 08 | `08_Vertical_Slice_Implementation_Plan.md` | 7 phases, tasks, timeline, milestones | ✅ current (X30 note added) |
| 09 | `09_Risk_Assessment.md` | Risks, mitigations, contingencies | ✅ current (X29 fixed) |
| 10 | `10_Acceptance_Criteria.md` | **Authoritative** acceptance criteria | ✅ authoritative for acceptance |
| R1 | `R1_Damage_Mechanics_Reference.md` | PoE research appendix | 📚 research notes (X24 fixed) |

> **Rename completed:** duplicate "06" resolved — `06A_` = combat math (authoritative),
> `06B_` = research notes.

### 1.2 Specifications added to close gaps

| # | File | Closes | Status |
|---|------|--------|--------|
| 00 | `00_Index_and_Decision_Log.md` | Index, decision log, defect register | ✅ this file |
| 11 | `11_Combat_Formulas_Specification.md` | A1–A7: hit/evasion/block, modifier modes, DoT, EHP, ailments, trigger runtime | ✅ written |
| 12 | `12_Progression_Specification.md` | B1: XP curve, all point economies, attribute scaling, respec | ✅ written |
| 13 | `13_Save_Load_Specification.md` | B2: save format, versioning, migration | ✅ written |
| 14 | `14_Itemization_and_Loot_Specification.md` | B3: affix pools, generation, drop tables, economy + weapon types & local/global mods | ✅ written |
| 15 | `15_Monster_AI_and_Boss_Specification.md` | B4, B5: AI states, boss phase triggers + monster rarity/mod system | ✅ written |
| 16 | `16_World_Map_Encounter_Specification.md` | B6, B10: maps, spawns, modifiers, endgame, achievements | ✅ written |
| 17 | `17_UI_UX_Specification.md` | B7: screens, HUD, inventory/tree/socket flows | ✅ written |
| 18 | `18_Content_Pipeline_and_Mod_SDK.md` | B9 + schema addendum (Trigger, StatusEffect, BaseItem, LootTable, MapData) | ✅ written |
| 19 | `19_Balance_Targets_and_Simulator_Spec.md` | B8: numeric balance targets, simulator matrix | ✅ written |
| 20 | `20_Story_and_Lore_Plan.md` | Story/lore production plan, Core + DLC content model (D-G05) | ✅ written |
| 21 | `21_Narrative_Bible.md` | **Canon source for narrative**: cosmology, eras, open-world region registry, factions, character sheets, act beats, codex drafts, thread/DLC hook map | ✅ written |
| 22 | `22_Environment_and_Scene_Specification.md` | Environment/scene design: 8-layer scene model, tileset/palette registry, lighting & ambience, motif placement (S1–S5), readability color standard, scene sheets AR01–AR14 | ✅ written |
| 23 | `23_Act_and_Map_Mechanics_Specification.md` | Act model & id block (ACT##), layout-key registry, geometry/room grammar, act gates (no hard level gates), pacing rules P-1–P-5, checkpoints/death flow, ActData schema | ✅ written |
| 24 | `24_Implementation_Handbook.md` | **How to build:** spec→module map, conventions, non-negotiable rules K-1–K-14, determinism playbook, Definition of Done, change protocol, test-id conventions, pitfall catalog (X01–X37 lessons), slice checklist | ✅ written |
| 25 | `25_Requirements_Traceability_Matrix.md` | **Traceability:** every D-* decision → spec section → `08` task → test; `10` acceptance → spec → test; test-id registry (collision rules); coverage-gap register | ✅ written |
| 26 | `26_Content_Authoring_Cookbook.md` | **Content recipes:** add skill/monster/boss/map/act/scene/item/affix/unique/lore/achievement/modifier/trigger/DLC drop — JSON examples, id cheat sheet, validation gates, slice count ledger | ✅ written |

### 1.3 Document rules

1. **Acceptance:** `10_Acceptance_Criteria.md` is authoritative. Checklists in `01` §12,
   `02` §10 and `08` are summaries and must defer to `10`.
2. **Combat math:** `06A` + `11` are authoritative. `06B` and `R1` are research notes and
   must not be quoted as decisions.
3. **Parameters:** values in §2 of this file are authoritative over every other document.
4. **Defects:** open defects are registered in §3; fix them in the owning document during
   the defect-fix pass, then tick them off here.

---

## 2. STANDARDIZED PARAMETERS (DECISION LOG)

### 2.1 Combat — `D-C##`

| ID | Parameter | Chosen value | Notes / replaces |
|----|-----------|--------------|------------------|
| D-C01 | Damage calculation order | 1 Base → 2 More/Less → 3 Increased/Reduced → 4 Conversion → 5 Resistance → 6 Penetration → 7 Crit → 8 Ailments → 9 other additive | steps 2–3 are commutative; fixes `06A` §2.1 ordering conflict |
| D-C02 | Damage formula | `Base × Π(1+Moreᵢ) × (1 + ΣIncreased − ΣReduced) × Conversion × 100/(100+EffRes) × Crit` | fixes GDD `(1+Reduced)` bug (would *increase* damage) |
| D-C03 | Modifier modes | `Added`, `Increased`, `Reduced`, `More`, `Less` — replaces `increased`/`reduced` booleans | Increased/Reduced **sum** into one additive group (generic + element-specific both count); More/Less each multiply individually |
| D-C04 | Crit multiplier | **200%** for player and monsters | agreed by 01/06A/06B |
| D-C05 | Crit chance | `(Base + Additional) × (1 + ΣIncreased) × Π(1 + More)`, clamp 0–100% | |
| D-C06 | Crit avoidance | `EffectiveCrit = CritChance × (1 − CritAvoidance)`, avoidance capped 100% | adopted from Last Epoch |
| D-C07 | Resistance caps | **Player [−50%, +50%]**, **Enemy [−50%, +75%]**; sum all sources, then clamp by target kind | `06A` sample code clamped everyone at +75 — must clamp per target kind |
| D-C08 | Resistance formula | `DamageTaken = Damage × 100 / (100 + Resistance%)` | |
| D-C09 | Penetration caps | **Physical 50%**, all other types (Fire/Cold/Lightning/Acid/Chaos) **75%**; `EffRes = clamp(Res − Pen, target's cap)` | resolves 50 vs 75 conflict between `06A`/`06B`/`R1` |
| D-C10 | DoT tick rate | **60/sec** (16.67 ms) | vs 30/sec in PoE/GD/LE |
| D-C11 | DoT stacking | **Poison/Bleed/Burn:** independent instances — every instance ticks, total DPS = Σ of instances, each keeps its own duration and snapshot; **re-application creates a new instance**. **Ignite:** highest instance only (re-applies refresh it). **Freeze/Shock/Stun:** single, refresh duration | replaces 3 conflicting definitions (GDD §5.5 / `06A` §2.4 / `06B` A.6) |
| D-C12 | DoT snapshot & kill credit | Snapshot values at application; **first DoT applied gets kill credit** | all research docs agree |
| D-C13 | DoT limits | **20 per target, 100 total** | `03` config said 10, `06B` said 20 |
| D-C14 | Hit chance | Attack skills only: `Hit% = clamp(Accuracy / (Accuracy + Evasion) × 100, 5, 100)`; Accuracy base 100 (+5/level, +gear, +passives); Evasion base 0 (+gear, +passives). **Spells always hit** (evasion is attack-only, PoE-style) | **new** — was referenced by acceptance criteria but undefined |
| D-C15 | Block | Rolled after a successful hit when `BlockChance > 0`; BlockChance clamped 0–75%; on block `DamageTaken × (1 − BlockEffectiveness)`, effectiveness clamped 0–75% | **new** |
| D-C16 | Damage conversion | Conversion **preserves total damage** (Σ after = Σ before); each resulting portion is resisted separately; conversion happens before resistance | fixes `06A` §2.5 example math (50+50+50 ≠ 100) |
| D-C17 | Vulnerable mechanic | **Not in vertical slice** | resolves `06A` step 8 vs `06B` "no vulnerable" |
| D-C18 | Trigger limits | Event budget **1000/tick (reset every tick)**, max recursion depth **10**, self-trigger blocked for effects < 0.1 s | `02` never reset the budget |
| D-C19 | DoT damage formula & multiplier | **Ailment DoT:** snapshots **pre-mitigation, pre-hit-modifier Base Damage (`HitDamageBase`)**, then applies DoT/element modifiers and target resistance **once** (zero double-dipping): `DoT DPS = (HitDamageBase × Ailment%) × type-group × (1+ΣIncDoT) × Π(DoTMulti) × 100/(100+EffRes)`. **Base-DoT skills (`baseDps`):** replace `HitDamageBase × Ailment%` with `StatusEffectData.baseDps`. **Ailment %:** Ignite 30, Poison 25, Bleed 40, Burn 20 (`19`). `DamageOverTimeMultiplier` = per-type additive group, **clamped Σ [0, +100%]** | closes gaps H1–H4 and resolves `07` §10.1 vs `11` §6.2 double-dipping (`X38`) |
| D-C20 | Increased-DoT group | `DamageOverTime` = one shared additive group ("X% increased Damage over Time"), separate from per-type hit groups; hit modifiers affect only the snapshot, never a live instance | gives pure-DoT builds their own scaling axis |
| D-C21 | Resource regeneration & sustain | In-combat baseline: `ManaRegen = 3.0% MaxMana/s`, `HealthRegen = 0.5% MaxHealth/s`. Out-of-combat (triggers `4.0 s` after last hit dealt or taken): `HealthRegen = 6.0% MaxHealth/s`, `ManaRegen = 10.0% MaxMana/s`, `ESRecharge = 33.3% MaxES/s` after `2.0 s` (`≤ 17 s` to full) | fills flaskless combat & `19` §4.3 recovery loop |
| D-C22 | Skill weapon scaling & Attack skills | Vertical-slice skills `SKL006 (Arcane Lash)` and `SKL008 (Acid Spray)` carry the `Attack` tag with `weaponDamageMultiplier` scaling off equipped weapon damage and rolling `Accuracy` vs `Evasion` (`D-C14`) | ensures all 6 weapon classes and `ASSASSIN-B` / physical builds function in slice (`X50`) |

### 2.2 Progression — `D-P##`

| ID | Parameter | Chosen value | Notes / replaces |
|----|-----------|--------------|------------------|
| D-P01 | Max level | **80** (vertical slice) | |
| D-P02 | Passive points | **40 at max level**: 1 point at level 1, then +1 every 2 levels → `ceil(Level / 2)`; slice tree must contain **≥5 Alternative pairs** so allocation forces real choices | replaces "120 (level + 1)" in GDD §7.1 (impossible at level 80) |
| D-P03 | Skill points | **Removed** — skills are acquired through gem drops (PoE-style) | deletes GDD §7.3; the currency had no defined use |
| D-P04 | Specialization points | 1 per level **after level 10 → 70 at level 80**; **content deferred** — slice implements accrual only, 0 specialization skills | fixes "80 by max level" (would need 81 levels) |
| D-P05 | Attribute points | **+3 per level**, freely distributed among STR / DEX / INT | fills GDD §4.4 gap ("stat increase") |
| D-P06 | Level-up rewards | auto **+4 Life, +2 Mana**; +3 attribute points (D-P05); passive point per D-P02 | replaces GDD "stat increase, passive point, skill point" |
| D-P07 | XP curve | `NextLevelXP(L) = round(100 × L^1.8)` — placeholder, tuned in the combat simulator (19) | **new** — no curve existed |
| D-P08 | Energy vs Energy Shield | **Energy** = offensive resource pool (max 100, spent by skills, gained by triggers). **Energy Shield** = defensive buffer included in EHP (recharge mechanics deferred past slice) | resolves naming collision between GDD §4.3 and `07` §8.1 |

### 2.3 Items & Loot — `D-I##`

| ID | Parameter | Chosen value | Notes / replaces |
|----|-----------|--------------|------------------|
| D-I01 | Affix counts by rarity | **Common 3** (2P + 1S, **capped at Tier 4**), **Magic 4** (3P + 1S, **capped at Tiers 3–4**), **Rare 4** (2P + 2S, **Tiers 1–2 unlocked + compound pools**), **Unique** = unique effects only (replace affixes) | ensures `Rare vs White ≥ 2×` at L40 (`19` B13); resolves `01`/`06B`/`02` counts (`X52`) |
| D-I02 | Item naming | Common/Magic: `[Highest-Tier Prefix] + [BaseType] + [Highest-Tier Suffix]`; Rare: two-word authored title (`14` §2.3); Unique: authored name | resolves multi-prefix naming ambiguity (`X52`) |
| D-I03 | Equipment slots | 10 slots: MainHand, OffHand, Helm, Chest, Gloves, Boots, Amulet, RingLeft, RingRight, Quiver — **no class restrictions**; requirements = level + attributes only | GDD §6.5 listed "Rangers" / "two-handed classes" in a classless game |
| D-I04 | Slice item count | **30 item definitions = 6 weapon bases + 24 armor/jewelry bases** (all 10 slots covered) | fixes `08` A.4 "6 × 5 rarities = 30" (only 4 rarities exist) |
| D-I05 | Socket-on-Skill canonical | Every Active Skill has **3 fixed Support Gem sockets** (`17` §2.5); equipment never grants or alters support sockets | resolves `00` §5 vs `14` §1.3 Staff "+1 socket" contradiction (`X54`) |

### 2.4 Content — `D-N##`

| ID | Parameter | Chosen value | Notes |
|----|-----------|--------------|-------|
| D-N01 | Content roster (Core & Slice) | 10 active skills, 12 supports, 40–60 passive nodes, 30 base items, 5 core monsters (`MON001–MON005`) + 6 Core bosses (`B01–B06`) + 2 side bosses (`SB01–SB02`), 8 core campaign/hub areas (`AR01–AR08`; slice = `AR01–AR03`) + 6 seeded resonance sites (`AR09–AR14`; `AR15–AR30` reserve) | unified across `05`/`08`/`15`/`16`/`19`/`21`/`22` (`X51`) |
| D-N02 | Support display names | "Increased Fire/Cold/Lightning/Acid/Chaos Damage", "Increased Area of Effect" | unifies 01 / 05 / 07 / 08 naming |
| D-N03 | Acid & Chaos | **Core** damage types (6 total damage types) | fixes `06B` §8.4 listing them as "nice to have" while 6 slice skills need them |
| D-N04 | Boss (Warlord) | 5000 HP; phases 100–67% / 66–33% / 33–0%; phase 3 ultimate: boss deals 100% damage for 10 s and is **immune except during 5 s vulnerable windows**; player must survive and CC | wording conflict in `06A` §4.3 resolved: "100% damage" refers to outgoing damage, immunity is separate |
| D-N05 | Boss loot | Guaranteed **1 unique drop + 3 rare items + 1 skill/support gem** | zero-currency invariant (`14` §8, `24` K-10); removes `"+ currency"` contradiction (`X53`) |

### 2.5 Technical — `D-T##`

| ID | Parameter | Chosen value | Notes / replaces |
|----|-----------|--------------|------------------|
| D-T01 | Threading | Combat core runs **single-threaded on the game main thread**; worker threads only for content load/validation | replaces `03` §6 worker-thread model (avoids snapshot/interpolation complexity in slice) |
| D-T02 | API style | Combat/skill execution is **synchronous** (`SkillResult Execute(...)`) — no `async` inside the combat core | determinism + supports the 0-allocation-per-tick target |
| D-T03 | Time source | **Game clock** (accumulated `deltaTime`), never `DateTime.UtcNow` | determinism, replay, pause/slow-motion |
| D-T04 | Vector type | `System.Numerics.Vector2` in core; `Godot.Vector2` only inside `src/Godot/` adapters | enforces "no Godot in combat core" golden rule |
| D-T05 | ICombatant surface | Per-type `ResistanceValue` + `Accuracy`, `Evasion`, `CritAvoidance`, `BlockChance`, `BlockEffectiveness` | `02`/`03` exposed a single `float Resistance` — unusable with 6 damage types |
| D-T06 | EHP | `EHP = Health + EnergyShield`; typed: `EHP_vs_X = (Health + EnergyShield) × (100 + EffectiveResX) / 100` | replaces both broken formulas (`02` §4.2, `04` §3.1) |
| D-T07 | Runtime config | `maxEntities: 1000` (hard cap), `initialEntityPool: 500`, `maxDoTPerTarget: 20`, `maxDoTsTotal: 100`, `maxEventBudget: 1000/tick`, `maxRecursionDepth: 10`, `combatTickRate: 60` | updates `03` appendix |
| D-T08 | Enum / tag casing | Targeting value `AoECircle`; skill tags include **`Attack`, `Spell`**; `requiredTags: ["All"]` = wildcard (compatibility check must special-case it) | fixes `04` vs `05` casing, missing tags, and the `"All"` compatibility bug |
| D-T09 | Performance | **Acceptance minimums:** 100 entities, 50 concurrent DoTs, 60 FPS, <1 ms combat tick, <500 MB. **Design targets:** 500 entities, 100 concurrent DoTs | reconciles `02` §6.2 (500/100) with `10` §9.4 (100/50) |
| D-T10 | 2D isometric engine space & physics | Godot 4.2 C# uses **`Node2D` / `NavigationRegion2D` isometric/top-down space (`1.0 meter = 64 px`)**, base player movement speed `4.0 m/s (256 px/s)`, stylized low-poly 2.5D/pre-rendered assets, 6 collision layers (`22` §1.2) | resolves `01` §11.1 vs `15` §8 / `22` §1 space ambiguity |
| D-T11 | Content ID vs Runtime Instance ID typing | Authored content IDs (`SkillId`, `PassiveNodeId`, `BaseItemId`, `MonsterId`, `AreaId`, `StatusId`) are **`string`** matching `^(MOD_[A-Z0-9]+_)?<PREFIX>[0-9]{2,3}$`; **`System.Guid`** is reserved exclusively for runtime entity/item instances | resolves `Guid` vs `"PNS001"` / `"SKL001"` mismatch (`X42`) |

### 2.6 Process — `D-G##`

| ID | Parameter | Chosen value |
|----|-----------|--------------|
| D-G01 | Source of truth | This file for parameters · `10` for acceptance · `06A` + `11` for combat math |
| D-G02 | Timeline | 17 weeks + 20 % buffer ≈ **20 weeks** (reconciles `08` §11 with `09` §6.3) |
| D-G03 | Test coverage | **90%+** overall; **100%** for combat & modifier calculations (reconciles `10` §10.1 with `08` §10.1) |
| D-G04 | Doc numbering | Single sequence `00`–`26` + `R1` (`21` = Narrative Bible, canon for story); never two files with the same number |
| D-G05 | Content model | **Core + DLC.** Core = base game (full acts, endgame loop, lore foundation). DLC = **data-only content drops** (new areas/quests/monsters/lore via the `18` pipeline) that never modify `00` decisions, combat formulas, or schemas — ship in batches; saves stay compatible (`13` §4.3) |

---

## 3. DEFECT REGISTER (all fixed in this pass)

Defects found during the document review. Every entry has been fixed in its owning
file and verified — status column shows ✅.

| ID | File | Defect | Sev | Status |
|----|------|--------|-----|--------|
| X01 | `04` §2.3 | `ItemSlot` enum lists `Boots` twice → compile error | 🔴 | ✅ fixed |
| X02 | `04` §3.1 | `EHP => Health * (1 + Mana * 0.5f)` — wrong stat, wrong formula (see D-T06) | 🔴 | ✅ fixed |
| X03 | `04` §2.4 | `PassivePointsAvailable++` mutates a get-only expression property → compile error; also increments every level (spec points must start at level 11) | 🔴 | ✅ fixed |
| X04 | `04` §2.4 | `GainExperience` handles only one level-up per call (no `while` loop) | 🟡 | ✅ fixed |
| X05 | `05` §5.2 | Example uses `"type": "FireResistance"` which is **not in the schema's own enum** → example fails validation | 🔴 | ✅ fixed |
| X06 | `05` §5.2 | `prefixes: ["Fire", "of Destruction"], suffixes: ["Staff"]` — prefix/suffix swapped; title says "Wand" but item is a Staff | 🟡 | ✅ fixed |
| X07 | `05` §9.1 | Pseudo JSON Schema uses non-existent keywords (`exists`, `validate`) | 🟡 | ✅ fixed |
| X08 | `05` §3.1 | Tag enum missing `Attack`, `Spell` (listed as legal in `07` §3.2) | 🟡 | ✅ fixed |
| X09 | `05` §3/§4 | Schema lacks fields used by `07`: `multihitCount`, `multihitInterval`, `summonId`, `summonDuration`, plus any Trigger schema | 🟡 | ✅ fixed |
| X10 | `05` §4/§5/§8 | Modifier `increased`/`reduced` booleans cannot express **More/Less** (see D-C03) | 🔴 | ✅ fixed |
| X11 | `07` §4.3 | Table defines `Increased` as *"More X modifier"* — semantically wrong | 🔴 | ✅ fixed |
| X12 | `07` §5.3 | `CheckCompatibility` has no special case for `requiredTags: ["All"]` → every wildcard support fails | 🔴 | ✅ fixed |
| X13 | `07` §10.1 | Worked example multiplies two *increased* modifiers (50×1.2×1.5=90); per D-C03 they must **sum** (50×1.7=85 → 68 after resist) | 🟡 | ✅ fixed |
| X14 | `07` §11.3 | Emberfall example uses `areaRadius`/`doTDamage`/`doTDuration` — not in schema (use `areaOfEffect` + `effects[]`) | 🟡 | ✅ fixed |
| X15 | `02` §4.5 | `string supportIds[]` — invalid C# syntax | 🟡 | ✅ fixed |
| X16 | `02` §4.7, `07` §8.3 | DoT/cooldown code uses `DateTime.UtcNow` (see D-T03) | 🔴 | ✅ fixed |
| X17 | `02` §4.6, `03` §4.3 | `async Task` in combat core (see D-T02); `03` §6 models a worker combat thread (see D-T01) | 🟡 | ✅ fixed |
| X18 | `02` §4.1, `03` §4.1 | `Vector2` in core interfaces — resolves to `Godot.Vector2` (see D-T04) | 🔴 | ✅ fixed |
| X19 | `03` §4.2 | `ICombatant.Resistance` is a single float (see D-T05) | 🔴 | ✅ fixed |
| X20 | `06A` §2.4 | Stacking rules self-contradict (Rule 1 example says "highest only" under "Independent"); subsection numbering `2.3.x` used inside §2.4 | 🔴 | ✅ fixed |
| X21 | `06A` §2.5 | Conversion example math: "50 Physical + 50 Fire + 50 Cold" from 100 base = 150 (see D-C16) | 🔴 | ✅ fixed |
| X22 | `06A` §3.2 | `ClampResistance(resistance, -50, 75)` applied to all defenders (see D-C07) | 🔴 | ✅ fixed |
| X23 | `06B` §8.4 | Acid/Chaos listed as "nice to have" though 6 slice skills require them (see D-N03) | 🟡 | ✅ fixed |
| X24 | `R1` §7.1 vs §6.1 | Recommends adopting Luck/bifurcated crits while §6.1 says "Our Design: No" | 🟡 | ✅ fixed |
| X25 | `01` §5.5 | Status table lists **Frozen twice** (3 s stun *and* 5 s slow) | 🟡 | ✅ fixed |
| X26 | `01` §6.5 | Class restrictions ("Rangers", "two-handed classes") in a classless game (see D-I03) | 🟡 | ✅ fixed |
| X27 | `01` §7 | Passive "120 points", specialization "80 by max" both impossible at level 80 (see D-P02/P04); §7.3 skill points undefined (see D-P03) | 🔴 | ✅ fixed |
| X28 | `01` §8.4 | "Boss health = 10× normal elite" → 4000, but content table says 5000 | 🟢 | ✅ fixed |
| X29 | `09` | Risk IDs don't match subsections (`RISK 2.1.4` inside §2.2, `3.1.3` inside §3.2, `4.1.3` inside §4.2, `5.1.3` inside §5.2) | 🟢 | ✅ fixed |
| X30 | `01/02/08` | Acceptance summaries must defer to `10` (see rule 1.3) | 🟢 | ✅ fixed |
| X31 | `19` §2.1 | Balance yardsticks "MELEE-B (Strength 2H melee)" don't match the slice archetypes Poison Assassin / Elemental Arcanist (`08` §2.2, `10` §9.2); also cited non-existent `01` §3 | 🔴 | ✅ fixed |
| X32 | `18` §3.6 | `endgameTierBase` max 4 contradicts `16` §5.1 base 20 (monsterLevel = 20 + (tier−1)×5) | 🟡 | ✅ fixed |
| X33 | `10` §3.2 | "Resistance Range −50…+50" contradicts D-C07 (enemy cap +75) | 🟡 | ✅ fixed |
| X34 | `17` §4.2 | Malformed cross-ref "§14 §5.3" (should be `14` §5.3) | 🟢 | ✅ fixed |
| X35 | `12` §3.1 | Editorial thinking-out-loud artifact ("240 if counting level 1's implicit3? No: …") | 🟢 | ✅ fixed |
| X36 | `15` §6.1 | Code comments cite "§16" — `15` has no §16; should reference document `16` | 🟢 | ✅ fixed |
| X37 | `20` §4.1/§4.2 | Boss intro unlocks "on aggro" but `unlock.event` enum has no `BossAggro`, and no field distinguishes the short intro line from the codex body | 🟡 | ✅ fixed (`BossAggro` + `introKey` added) |
| X38 | `07` §10.1 vs `11` §6.2 | DoT snapshot double-dips hit-damage `%Increased` and skips resistance instead of snapshotting pre-modifier `HitDamageBase` (`D-C19`) | 🔴 | ✅ fixed |
| X39 | `06A` §3.2 vs `11` §2.3/§9 | `CalculateDamage` / `CalculateHit` dropped multi-element converted damage channels (`D-C16`) | 🔴 | ✅ fixed |
| X40 | `06A` §3.2 vs `11` §2.1/§9 | Block rolled before Crit instead of Crit (step 8) before Block (step 9) | 🔴 | ✅ fixed |
| X41 | `01` §4.1/§4.4 | Legacy 25 passive points / 45 nodes / skill points / `1000 × L²` XP contradicted `D-P01–P07` | 🔴 | ✅ fixed |
| X42 | `03` §4.3, `04` §2.4, `13` §2.1 | Authored string content IDs (`SkillId`, `PassiveNodeId`) typed as `Guid` (`D-T11`) | 🔴 | ✅ fixed |
| X43 | `04` §2.4 | `PassivePointsAvailable` granted 1 at level 2 (`Level / 2` vs `ceil(Level / 2)`) and `Experience` scaled `0..100` vs normalized `[0.0, 1.0)` | 🟡 | ✅ fixed |
| X44 | `04` §2.2/§3.1 | `TargetingType.AreaOfEffect` vs `AoECircle`, and stale 17-value `ModifierData.type` list | 🟡 | ✅ fixed |
| X45 | `02` §4.2 | Broken `DerivedStats.EHP => Health * (1 + EnergyShield * 0.5f)` (`D-T06`) and additive `StatValue` bug | 🔴 | ✅ fixed |
| X46 | `02` §4.4, `03` §4.2 | `ICombatant` omitted per-type resistances/penetration, `Accuracy`, `Evasion`, `CritAvoidance`, `Block`, `EnergyShield` (`D-T05`) | 🔴 | ✅ fixed |
| X47 | `02` §4.7, `03` §7.2/App. A | `DoTManager` used `string` entity keys and cap `10` instead of `Guid` keys and `20` per target (`D-C13`, `D-T07`) | 🟡 | ✅ fixed |
| X48 | `05` §3–§8, `18` §3 | Missing `MOD_` regex prefixes, missing Projectile/Cone/Line/Weapon fields, `duration` vs `durationSeconds`, missing `PassiveNodeData` `definitions`, missing `18` `§3.7–§3.12` schemas, `MapData` `AR##_` vs bare `AR##`, and illegal `"level"` exit gate (`23` `T-3`) | 🔴 | ✅ fixed |
| X49 | `26` R3/R5/R8/R9/R10/R14 | Recipe JSONs used invalid `MaxLife`, `aiBehavior: Melee`, `baseItem`, legacy `StatusEffect` keys, and `ACH_CLEAR_AR15` | 🟡 | ✅ fixed |
| X50 | `01` §5.2, `08` App. A.1 | All 10 starter skills tagged `Spell` leaving `Attack` & 6 weapon bases unexercised (`D-C22`) | 🟡 | ✅ fixed |
| X51 | `01`, `05`, `07`, `08` | Legacy Goblin/Orc/Demon names & broken `STE_BURN_01`/`SUM_VORTEX` IDs contradicted Ashen Reach canon (`D-N01`) | 🟡 | ✅ fixed |
| X52 | `01` §6.3, `02` §4.8, `05` §5.2, `14` | Rarity affix counts/tier caps (`3/4/4`, `T4`/`T3–4`/`T1–2`) & multi-prefix naming ambiguity (`D-I01`, `D-I02`) | 🟡 | ✅ fixed |
| X53 | `14` §6.3, `15` §7, `16` §2.1/§7.1, `23` §2.3 | Boss loot `"+ currency"` / `10 Magic` vs `1 Unique + 3 Rare + 1 Gem` (`D-N05`), `AR03_WARLORD_KEEP` / `ACH_###` / `ACH_ACT##` ID drift | 🟡 | ✅ fixed |
| X54 | `14` §1.3 vs `00` §5 | Staff implicit `+1 socket` contradicted Socket-on-Skill canonical design (`D-I05`) | 🟡 | ✅ fixed |
| X55 | `11` §4.5–§4.6, `12` §3.4, `01` §11.1, `22` §2.1/§6.4 | Missing cast/interrupt & OOC sustain math (`D-C21`), starter loadout, and explicit `1m = 64px` / 6-layer physics / hazard registry (`D-T10`) | 🟢 | ✅ fixed |
| X56 | `07` §3.3, `14` §3.1, `15` §6, `18` §3.4, `26` R8 | `AffixData` lacked explicit `scope` (`Local`/`Global`), `14` §3.1 had flat non-schema fields, `07` §3.3 `SKL001` used invalid `"Primary"` / unvalidated modifiers, and `15` §6 had typo `Screem` | 🟡 | ✅ fixed |

---

## 4. GAP REGISTER (why the new specs exist)

| Gap | Closed by | Blocks |
|-----|-----------|--------|
| H1: No DoT **damage formula** existed | `11` §6.2 + D-C19 | Phase 1 balance |
| H2: **Hit→ailment %** undefined (how much of a hit becomes DoT) | `11` §6.2, values in `19` §2.5 | Phase 1 balance |
| H3: No **"increased DoT"** scaling group | D-C20 (`11` §6.2) | Phase 1 build variety |
| H4: No **per-type DoT multiplier** | D-C19 (`11` §6.2) | Phase 1 build variety |
| Hit/Evasion/Dodge/Block formulas undefined | `11` | Phase 1 acceptance |
| Modifier Added/Increased/Reduced/More/Less semantics | `11` | Phase 0 stat engine |
| DoT stacking: 3 conflicting definitions | `11` | Phase 1 |
| EHP / defensive layers: 2 broken formulas | `11` | Phase 1 balance |
| Energy vs Energy Shield undefined | `11`, `12` | Phase 2 resources |
| Trigger engine runtime rules + Trigger JSON schema | `11`, `18` | Phase 2 |
| XP curve, point economies, attribute scaling | `12` | Phase 3 |
| Save format, versioning, migration | `13` | Phase 3 & 6 |
| Affix pools, generation rules, drop tables | `14` | Phase 4 & 6 |
| Enemy AI states, boss phase trigger conditions | `15` | Phase 5 |
| Map/spawn/modifier rules, achievements | `16` | Phase 5 & 6 |
| UI flows (inventory, tree, socketing, tooltip) | `17` | Phase 5 |
| Mod SDK, hot-reload, schema addendum | `18` | Post-slice |
| Numeric balance targets for the simulator | `19` | Every phase |
| Story/lore undefined; no batch content-drop model | `20` (D-G05) + `21` (canon) | Content roadmap (W2+, bible W1 delivered) |
| No environment/scene design doc (scene model, palette, readability of scenes) | `22` | Art production (P3) + W2 area authoring |
| Act mechanics undefined (data model, gates, completion, layout grammar, pacing rules) | `23` | Phase 5/6 map & act implementation |
| No implementation guidance (module map, DoD, change protocol, determinism rules) and no decision→task→test traceability | `24` + `25` | Every phase — faster, correct implementation |
| No content-authoring how-to (recipes per content type, id allocation, count ledger) | `26` | W2 content production + DLC drops |
| Art/audio pipeline, CI conventions, localization | — | P3, deferred by agreement |

---

## 5. POST-SLICE BACKLOG (recorded, not planned)

From the PoE2 mechanics review — **not** part of the vertical slice, not in the gap
register above, not estimated:

| Item | Disposition |
|------|-------------|
| Dodge roll | **Rejected** — not adopted (i-frame movement not in design) |
| Life/mana flask | **Adopted (online runtime)** — finite charge/cooldown Life and Mana flasks shipped in `GameSessionController` / `web-client/` (see §6 v1.12); original flaskless baseline still documented in `D-C21` |
| Skill combos | Deferred post-slice |
| Spirit resource | Deferred post-slice |
| Weapon-set swapping | Deferred post-slice |
| Gold economy | Deferred post-slice |
| Socket-on-skill | Already matches our design — no change |
| Telegraphed boss attacks | Already present in `15` — no change |

---

## 6. VERSION HISTORY

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-01-05 | Initial index, standardized parameter set (D-##), defect register (X##), gap register |
| 1.1 | 2026-11-13 | New specs `16`–`19` written (gaps closed, status ✅); DoT damage upgrade **D-C19/D-C20** (formula, ailment %, DoT multiplier groups, `11` §6.2, tests T18–T21); monster rarity/mod system (`15` §6.2); weapon types + local/global mods (`14` §1.3/§1.4); renamed `06A`/`06B` (duplicate "06"); renamed `PoE_Damage_Mechanics_Reference` → `R1` and skill Firestorm → Emberfall; **all defects X01–X30 fixed**; PoE2 review recorded (§5) |
| 1.2 | 2026-11-13 | **Story/lore plan `20`** + content model **D-G05** (Core + DLC, id blocks, canon gates); `19` gains ailment/DoT targets §2.5 (closes H1–H4 "pending `19`"), monster scaling §3.3, spawn density §6.3, sim tests B16–B19; yardsticks renamed ASSASSIN-B/ARCANIST-B; `10` gains DoT acceptance (T18–T21, B16); **defects X31–X36 fixed** |
| 1.3 | 2026-11-13 | **Narrative Bible `21`** (Wave 1 ✅): canon rules, cosmology (planes ↔ 6 damage types, breaches as DLC carrier), calendar AF, open-world region registry (Core AR01–44 + DLC blocks), factions, Warlord character sheet, detailed act beats, 12 codex drafts (LRE001–012), threads T1–T9 with owning drops, DLC playbook, glossary; `20` id blocks resized for full Core (D-G04 row, W1 delivered) |
| 1.4 | 2026-11-13 | **Skills explained in canon** — `21` §2.5 fallglass & invocation (active gem = shard, support = lens, tags = fallglass physics, Mana/cooldown fiction, classless democratization, gems-as-loot, DLC hook: new breach → new gems as data); glossary +4 terms, LRE013 draft, thread T10; pointers added in `07` §2.1 / `01` §5.1; `20` gains LoreFragment word budget (40–80), W0 row corrected |
| 1.5 | 2026-11-13 | **Narrative depth layer** in `21`: §3.3 hour-by-hour of AF 0; §3.4 four contested accounts (Hymn/Rook/Hearthfall/Ilvara — contradictions owned by T3–T5); §6.5 secrets (Warlord's daughter-voice, Ilvara's accepted radius, Corvin's silence, Rook's skipped hour); §13 depth toolkit — voice registry V0–V5, motif registry, depth rules D1–D6; 3 voice drafts LRE014–016 (W2); glossary +11 terms; acceptance B7 + T-CANON6/7; `20` §6.3 voice exception, W2 row |
| 1.6 | 2026-11-14 | **Core content fleshed out** in `21`: §4.3 area narrative sheets AR04–AR08 (Hearthfall/Glass March/Cinderwatch/Drowned Ossuary/Pass of Spears), §4.4 resonance-site framework + 6 seeded sites AR09–14 (one per plane), §7.4 full Core act order (hub between acts), §7.5 boss arc seeds B02 The Answering Flame / B03 The Ossuary King + slots B04–06, drafts LRE017–022, **6 Unique flavor texts UNI001–006** (W0 deliverable complete), reeve named Odvar Stenn, item naming pattern; `16` pointer, `20` W0/W2 rows |
| 1.7 | 2026-11-14 | **Act boss story specs `21` §14** (B01–B03): what player knows pre-fight, V5 intro lines (`introKey`), phases-as-narrative (B01×3 endgame / B02–B03×2 campaign per `06B`), death & world-state changes (endgame unlock / T5 route / T2 armed), drop affinities UNI001–003, codex drafts LRE023–024; §9 T2/T5 status updated, B4 covers §14; **defect X37 fixed** (`BossAggro` event + `introKey` in `20` §4.2) |
| 1.8 | 2026-11-14 | **New specs `22` + `23`** (D-G04 → `00`–`23`): `22` environment/scene — 8-layer scene model, tileset/palette registry (14 keys), lighting/ambience, environmental-storytelling rules S1–S5, readability color standard, scene sheets AR01–AR14 with vignettes/motifs, weather/FX, acceptance E1–E9 + T-SCENE1–8; `23` act/map mechanics — ACT## id block (row added to `20` §2.3), layout-key registry (`linear`/`rooms`/`hub`/`arena_single`/`crossroads`), geometry & room grammar, boss-arena contract, gates T-1–T-6 (no hard level gates), pacing rules P-1–P-5, checkpoints/death, ActData schema draft, acceptance A1–A10 + T-ACT1–8; pointers in `16` §2.2 / `21` §7.4; `10` Phase 5 gains act/scene checks; 2 gap rows |
| 1.9 | 2026-11-14 | **Implementation support set `24`–`26`** (D-G04 → `00`–`26`): `24` Implementation Handbook — reading order by role/phase, spec→module map, conventions N-1…N-17, non-negotiables K-1…K-14, determinism playbook (7 rules), content pipeline quick path, 4-part Definition of Done, change protocol, test-id conventions with collision rule, pitfall catalog (X01–X37 defect classes), slice checklist; `25` Traceability Matrix — all D-C/D-P/D-I/D-N/D-T/D-G decisions → spec → `08` task → test, `10` acceptance → spec → test, full test-id registry (T/P/S/I/A/W/U/C/B + prefixed namespaces) + coverage-gap rules R-1…R-5; `26` Content Authoring Cookbook — 15 recipes (R1–R15: skill, support, monster, boss, map, act, scene, base/affix, unique, passive, lore, achievement, map modifier, trigger/status, DLC drop) with copy-ready JSON, id allocation cheat sheet, validation-gate tables, slice content-count ledger; 2 gap rows |
| 1.10 | 2026-11-14 | **Full suite standardization & world/boss/scenery expansion (`X38–X55`):** reconciled combat math (`06A`/`11`/`07` DoT pre-modifier snapshot `D-C19`, OOC regen `D-C21`, `SKL006`/`SKL008` `Attack` scaling `D-C22`, `AllElementalResistance`, Crit before Block, 6-channel `Span<float>` conversion); aligned progression/items (`01`/`02`/`04`/`12`/`14` tier caps `D-I01`, multi-prefix naming `D-I02`, Socket-on-Skill `D-I05`, `string` content IDs `D-T11`); completed schema suite (`05`, `18` `§3.7–§3.12`, `26` recipes); expanded canon-aligned areas/scenery/hazards/physics (`16` §1.2 `AR01–AR14`, `22` §2.1 `1m=64px` & 6 collision layers + §6.4 `HZ_01–06`, `23` `ACH013–015`) and full Core boss/sub-boss roster (`15` §7.6 & `21` §7.5/§14.4–14.5 `B01–B06`, `SB01–02`, `LRE025–027`); updated `25` RTM (`D-C21–22`, `D-I05`, `D-T10–11`, `T1–T24`, `X01–X55`) |
| 1.11 | 2026-11-14 | **100% Data-Ready Content Catalogs & Schema Alignment (`X56`):** authored complete canonical slice data catalogs across `07` App. A (`SKL001–010`, `SUP001–012`, `STE001–010`), `12` §4.5 (`PNS001–040` with 6 Alternative pairs & 4 Keystones), `14` §7.1–§7.3 (`BASE001–030`, 20 core affixes `T4–T1`, `UNI001–006` matching `21` §8.9), and `15` §6 (`MON001–005` & `B01` full stats/resistances/AI); added `AffixData.scope` to `18` §3.4 & `26` R8 and aligned `07` §3.3 + `14` §3.1 examples against `05`/`11`/`18` schemas |
| 1.12 | 2026-12-23 | **Web-First Hardening & Architecture Baseline:** pivoted to **Web-First** (`web-client/` sole active online client; `src/Rpg.Godot` frozen per `src/Rpg.Godot/FROZEN.md`, `Rpg.Simulator` decoupled via `Rpg.Content.Assets`); promoted `data/` JSON (incl. `data/locales/{en,vi}.json` & `data/CraftingOrbs/`) to immutable runtime catalog truth with locked `PerfProbe` SHA256 (`ee99ea8a3792eea8`); added standard EF Core `8.0.11` SQLite Migrations + provider-agnostic `Database:Provider` seam (`Sqlite` active); exported `schemas/openapi.v1.json` + TS codegen (`gen:api`); added Vitest suite & `.github/workflows/ci.yml`; decomposed `SocialEconomyService`, `GameView`, `isoRenderer`, and CSS; adopted finite charge/cooldown Life/Mana flasks in online runtime (§5 updated) |
| 1.13 | 2026-12-23 | **Hub & UI Game-Grade Overhaul (Waves UI-1–UI-4, `ui_profile: expressive`):** repaired `AR04` Hearthfall Sanctuary stations/exit portal walkability & one-time shrine reward gating; extended `GameHub` (`Ping`, `Party` chat, `PickupLoot`, `InteractObject`, `UseExitPortal`, `ReturnToHub`, `ReturnFromHubPortal`, `CastSkillOnTarget`, `HubFeedback`, `PayoutReceived`), snapshot telemetry (flask charges, statuses, hazards, telegraphs, tracked quests, sequenced audio/VFX, `BuildVersion`), economy tooltip hydration, and REST `/inventory/salvage` + `/world/town-portal`; upgraded isometric renderer (14 biome palettes `AR01`–`AR14`, alt/boss-door/secret-wall/shrine tiles, curated props/portraits/`SUP001–012`, hitboxes, hazard/telegraph visuals, minimap markers), 8-slot ARPG HUD (`TargetFrame`, `BossFrame` portrait/phase ticks/cast bar, `ToastStack` deduplication, `LiveEventBanner`, status tray, quest tracker, `ChatWidget` Party tab & Area filter), all drawers/modals (`ItemTooltipCard`, `NpcDialogueModal` centering, `SkillTreeGraph` tag compatibility, `WorldAtlasGraph` legend/multi-line names, `SocialEconomyDrawer` `CANONICAL_TRADE_CURRENCIES` + previews + confirm modals, `AuthScreen`/`CharacterSelectScreen`/`SettingsDrawer` 8 slots), and full `en`/`vi` UI parity (`z-craft` 100/100 expressive, 60/60 files) |
| 1.14 | 2026-12-23 | **Package A — Canon Narrative Closure & Live G1–G5 Dual-Track Endgame:** authored `LRE014–LRE034` (34 total lore entries across `V0–V5`, `AR04–AR14`, `B02–B06`, `SB01–SB02`; `0` `ContentValidator` warnings under `en`/`vi`), added `QST_ENDGAME_02` (*Chorus of the Breaches*), `QST_ENDGAME_03` (*Ascent of the Endless Spire*), post-`B01` dialogue (`ASY_3`, `ROK_4`, `SMT_3`), and `CrucibleRecipeCatalog` (`BP_CMP001–BP_CMP008`); activated live **G1** Rare Affix Packs, **G2** Boss Choreography (telegraph, hazards, add cap `<=6`, vulnerable `+25%`, enrage), **G3** Bestiary Mastery & boss aggro V5 toasts, **G4** Ash Crucible experimentation/crafting, and **G5** zero-fee Endless Spire (`AR09–AR14`, non-milestone boss exclusion, 5-floor milestone bosses); persisted G3–G5 via `SaveModel` + EF Core migration `AddHighestSpireFloor` (`sort=spire` leaderboard); added REST `/crafting/crucible/{experiment,craft}` + `/spire/{enter,abandon}`, OpenAPI regen (`gen:api`), and web-client `CrucibleDrawer`, `SpireBanner`, `MapDrawer` Spire tab, `BestiaryCodexPanel` (`CharacterDrawer` Codex tab), and G1/G2 combat aura/state visuals (`z-craft` 100/100 expressive, 64/64 files; `PerfProbe` SHA256 `ee99ea8a3792eea8` unchanged) |
