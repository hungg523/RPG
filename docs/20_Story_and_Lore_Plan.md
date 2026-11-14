# STORY & LORE PLAN (CORE + DLC)
## Next-Generation ARPG Framework

> **Authority:** New spec — closes the narrative gap (story/lore undefined, no
> content-drop model) in `00_Index_and_Decision_Log.md` §4 and implements decision
> **D-G05** (Core + DLC content model). This is a **plan for producing** the narrative,
> not the narrative itself: the written canon lives in `21_Narrative_Bible.md`
> and in `Content/Lore/` JSON entries (§4).
> All proper nouns below are **working names** — they are data (go through `Loc.Key()`,
> `17` §10) and can be renamed without touching any system.

---

## TABLE OF CONTENTS

1. [Purpose & Scope](#1-purpose--scope)
2. [Narrative Architecture: Core vs DLC](#2-narrative-architecture-core-vs-dlc)
3. [Core Story](#3-core-story)
4. [Lore Delivery Systems](#4-lore-delivery-systems)
5. [DLC Framework](#5-dlc-framework)
6. [Writing Pipeline & Standards](#6-writing-pipeline--standards)
7. [Production Schedule (Waves)](#7-production-schedule-waves)
8. [Acceptance Criteria](#8-acceptance-criteria)
9. [Validation Test Cases](#9-validation-test-cases)

---

## 1. PURPOSE & SCOPE

### 1.1 Why this document exists

`01` §8 defines *what* content exists (acts, maps, monsters) but nothing defines *why*
it exists — there is no premise, no canon, no writing process, and no model for shipping
story content in batches. This plan fixes that with the **Core + DLC** model (D-G05):

- **Core** = the base game's complete narrative (3 acts + endgame framing + lore
  foundation), written first.
- **DLC** = data-only content drops that extend canon in batches, never rewrite it.

### 1.2 Scope

| In scope | Out of scope |
|---|---|
| Narrative architecture (Core vs DLC) | Cinematics / voiced dialogue production |
| Core premise, act structure, factions | Quest engine implementation (out of slice, `08` §2.1) |
| Lore delivery channels & entry schema | Marketing copy, store pages |
| Writing workflow, style rules, review gates | Translation itself (data-ready only, `17` §10) |
| Wave schedule & acceptance criteria | Player-name / chat moderation |

### 1.3 Relationship to other documents

| Doc | Relationship |
|-----|--------------|
| `01` §8/§9 | Supplies the *skeleton* (acts, areas, bosses); this doc gives it a *story* |
| `15` / `16` | Canonical monster/area lists — lore entries must cover exactly these ids |
| `17` §7.2 / §10 | Flavor text + `Loc.Key()` are the delivery rails for all written text |
| `18` | Lore entries are content: same load/validate/hot-reload pipeline |
| `13` §4.3 | Saves referencing missing DLC lore load tolerantly (never crash) |
| `21_Narrative_Bible.md` | The actual canon; this doc only defines how it is produced |

---

## 2. NARRATIVE ARCHITECTURE: CORE VS DLC

### 2.1 Layer table

| Layer | Core (base game) | DLC (each drop) |
|-------|------------------|-----------------|
| Premise & world history | **Defined once**, authoritative in `21` | Extends; **never contradicts or retcons** |
| Acts / regions | Acts 1–3 complete (`01` §8.1) | New chapters/regions after Core ships |
| Boss arcs | The Warlord + Core roster | Self-contained arc per drop (≥1 boss) |
| Factions | 2–3 Core factions (§3.3) | May add a faction; may not redefine a Core one |
| Systems & numbers | `00` decision log — **untouchable** | Data-only; no formula/decision changes (D-G05) |
| Save compatibility | baseline | additive ids only; old saves load (`13` §4.3) |

### 2.2 Immutable rules for DLC

1. **Canon protection:** a DLC may *add* lore entries but may **not edit or delete**
   Core `LRE###` entries (registry enforces it, §4.2).
2. **No code required:** everything a DLC ships is content already supported by `18`
   (areas, monsters, items, achievements, lore) — same bar as the Mod SDK (§6.5 of `18`).
3. **No `00` edits:** a DLC that needs a decision-log change goes back through review
   *before* production (§8 N7).
4. **Versioning:** each drop bumps `contentVersion` (`05` §2); `formatVersion` of saves
   never changes for content-only drops (`13` §4.1).

### 2.3 Content id blocks (allocated per owner)

Ids are globally unique (`18` §2.2), so blocks are reserved up front. Area/monster/boss
blocks are sized for the **full Core** (`01` §9.3: 10+ endgame maps, 5+ bosses), not
just the slice:

| Id space | Core | DLC 1 | DLC 2 | DLC 3 … |
|----------|------|-------|-------|---------|
| Areas `AR##` | AR01 – AR44 | AR45 – AR59 | AR60 – AR74 | AR75 – AR89 (AR90–99 reserve) |
| Monsters `MON###` | MON001 – MON099 | MON100 – MON149 | MON150 – MON199 | MON200 – MON249 (250–999 reserve) |
| Bosses `B##` | B01 – B19 | B20 – B39 | B40 – B59 | B60 – B79 (B80–99 reserve) |
| Uniques `UNI###` | UNI001 – UNI199 | UNI200 – UNI299 | UNI300 – UNI399 | UNI400 – UNI499 (500–999 reserve) |
| Lore entries `LRE###` | LRE001 – LRE199 | LRE200 – LRE399 | LRE400 – LRE599 | +200 each |
| Achievements `ACH###` | ACH001 – ACH099 | ACH100 – ACH199 | ACH200 – ACH299 | +100 each |
| Acts `ACT##` | ACT01 – ACT09 | ACT10 – ACT14 | ACT15 – ACT19 | ACT20 – ACT24 (ACT25–99 reserve) |

Remaining content types (`BASE###`, `AFX_*`, `STE###`, `TRG###`, `MPD##`) allocate
owner blocks on first use under the same rule. Region→slot mapping lives in
`21_Narrative_Bible.md` §4 (the region registry is the narrative view of this table).

An L4 lint rule (`18` §4.1) fails CI when a file uses an id outside its owner's block.

---

## 3. CORE STORY

### 3.1 Premise (working draft — canon finalized in `21`)

**The Sundering.** The boundary between the material world and the raw elemental planes
— the **Veil** — was thin but intact. An arcane order sought to tap the Veil to power an
age-ending ward; the ritual failed and shattered it. Fire and chaos rained down on the
heartland in a single apocalyptic night.

- The blast's first impact site became the **Ashen Fields** (`AR01`): glassed earth,
  ash that never settles, and dead who rise again as **Hollow Thralls** — bodies
  hollowed by the residue of the fall.
- The order's survivors became the **Ashen Choir**: they worship the fire that fell,
  calling the catastrophe a baptism. Their fire mages are the **Cinder Acolytes**.
- Chaos seeped downward into the old burial grounds — the **Sunken Crypt** (`AR02`) —
  twisting what rested there: **Plague Hounds** (beasts warped by chaos) and the
  **Bone Guard** (the old kingdom's royal guard, still standing watch, now animate).
- The **Warlord** — the realm's commander — held the pass at his keep (`AR03`) to buy
  the evacuation time. Refusing to abandon his post, he allowed a dying archmage to
  bind a shard of the raw fire into him. He survived and could not be killed, but the
  shard eroded his mind: he still holds the keep against an enemy that never came.
  His ward-spirits — the **Storm Sirens** — circle the battlements he can no longer
  leave.

**The player** is a wanderer arriving after the fall: classless (D-I03), faction-unlocked
by choice, drawn to the ash fields by rumor and ruin.

> **Themes:** duty curdling into obsession; fire as salvation *and* damnation; the dead
> as the last thing still doing their job. Grim Dawn × PoE tone: bleak, grounded,
> mythic in small doses.

### 3.2 Act structure (maps story onto `01` §8.1 + slice areas `16` §1)

| Act | Slice area | Levels | Story beat | Roster (`15` §6) |
|-----|-----------|--------|------------|------------------|
| **Act 1 — The Beginning** | AR01 Ashen Fields | 1–10 | Arrive; learn what the Sundering was; push back the thralls and the Choir's advance scouts | M01, M02, M03 |
| **Act 2 — The Challenge** | AR02 Sunken Crypt | 10–20 | Descend into the corrupted burial ground; learn the crypt's history and how deep the chaos reached | M01, M02, M03, M04 |
| **Act 3 — The Endgame** | AR03 Warlord's Keep | 20+ | Assault the keep; learn the Warlord's bargain; face what he became | M01, M03, M04, M05 + B01 |

The slice ships **one representative area per act**; the full Core expands each act to
multiple areas (post-slice roadmap, `16` §1) using the same three-act spine.

### 3.3 Factions (Core)

| Faction | Role | Player relation |
|---------|------|-----------------|
| **Ashen Choir** (working) | Antagonist cult of the Sundering; Cinder Acolytes are its rank and file | Fights the player on sight (Act 1) |
| **Wardens** (working) | Remnant defenders who held the pass with the Warlord; now scattered | Implicit ally; source of lore fragments (post-slice NPC layer) |
| **The Bound** (working) | The Warlord's animating shard + his still-loyal dead | Final obstacle (Act 3); no dialogue, only combat |

Factions gate **lore and dialogue only** — never stats, gear, or skills (the game is
classless and factionless mechanically, D-I03).

### 3.4 Core roster — narrative roles

| Id | Name | Narrative role |
|----|------|----------------|
| M01 | Hollow Thrall | The Sundering's cheapest victim — what happens to anyone caught in the fall |
| M02 | Cinder Acolyte | The Choir's rank and file; true believers, not monsters |
| M03 | Plague Hound | Chaos made flesh; shows the corruption is spreading downward |
| M04 | Bone Guard | Duty beyond death — mirrors the Warlord's theme |
| M05 | Storm Siren | Bound ward-spirit of the keep; proof the Warlord's wards still function |
| B01 | The Warlord | Tragic boss: still doing his job, long after the job ended |

### 3.5 What "Core narrative complete" means

1. `21_Narrative_Bible.md` written (premise, timeline, factions, character sheets).
2. Full Act 1–3 area/quest text (post-slice expansion of §3.2).
3. Lore entries for every Core area, monster, boss, and Unique (§4).
4. Endgame framing text (why the player re-runs `AR03` at higher tiers — the loop is
   canonized as "the shard's resonance", so repetition has a story reason).
5. Style + trademark review signed off (§6.3).

---

## 4. LORE DELIVERY SYSTEMS

All channels are **data-driven** — no hand-written UI copy (`17` principle P3).

### 4.1 Channels

| # | Channel | Source | When shown |
|---|---------|--------|------------|
| 1 | **Codex / bestiary** | `LoreEntry` JSON (§4.2) | Unlocks on first kill / area entry / item find |
| 2 | **Item flavor text** | `flavorText` on Uniques (`17` §7.2) | On hover, italic |
| 3 | **Area intro card** | `LoreEntry kind: Area` | On area entry (first time only) |
| 4 | **Boss intro** | `LoreEntry kind: Boss` (`introKey` line) | On boss aggro (first time only) — event `BossAggro` |
| 5 | **Environmental** | art/prop placement (`01` §11) | continuous — no text |
| 6 | **Achievement names** | `16` §7.2 | toast + panel — follow §6.3 style |
| 7 | **Loading-screen tips** | `LoreEntry kind: Tip` | loading screens |

### 4.2 LoreEntry schema (draft — lands in `18` §3.7 when implemented)

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/LoreEntry.json",
  "type": "object",
  "required": ["id", "kind", "name", "bodyKey"],
  "properties": {
    "id":   { "type": "string", "pattern": "^LRE[0-9]{3}$" },
    "kind": { "enum": ["Area", "Monster", "Boss", "Item", "Faction", "LoreFragment", "Tip"] },
    "name": { "type": "string", "maxLength": 60 },
    "bodyKey": { "type": "string", "$comment": "Loc.Key() — never raw text (17 §10)" },
    "introKey": { "type": "string", "$comment": "optional short boss/area intro line (voice V5, 21 §14); shown on aggro, bodyKey in bestiary [X37 fixed]" },
    "unlock": {
      "type": "object",
      "properties": {
        "event": { "enum": ["AreaEntered", "BossAggro", "MonsterKilled", "BossKilled", "ItemFound", "Manual"] },
        "refId": { "type": "string", "$comment": "AR##/MON###/B##/UNI### the entry is about" }
      }
    },
    "hidden": { "type": "boolean", "default": false },
    "maxWords": { "type": "integer", "minimum": 5, "maximum": 80 }
  }
}
```

- **Registry policy:** DLC content may **add** `LRE` ids from its block (§2.3) but a
  load-time rule rejects any attempt to redefine a Core `LRE001–199` id.
- Unlocking is **event-driven** (subscribes to `04` §5.3 events, same pattern as
  achievements in `16` §7.1) — never polled.

### 4.3 Word budgets (lint-enforced)

| Kind | Budget (words) |
|------|----------------|
| Area / Boss | 25 – 50 |
| Monster / Faction | 40 – 80 |
| LoreFragment | 40 – 80 |
| Item flavor (Unique) | 15 – 30 |
| Tip | 10 – 20 |

Over-budget entries fail the L4 lint (§9 T-LORE2) — short is a feature: ARPG players
read in combat breaks, not novels.

---

## 5. DLC FRAMEWORK

### 5.1 Anatomy of a DLC drop

| Component | Required | Notes |
|-----------|----------|-------|
| Bible addendum (new region/arc chapters) | ✅ | appends to `21`; never edits Core chapters |
| Areas (≥ 2: 1 campaign/chapter + 1 dungeon or endgame map) | ✅ | id block §2.3 |
| Monsters (≥ 3) + boss (≥ 1) | ✅ | stat model per `15` §6.1, balance per `19` |
| Items (bases + Uniques with flavor) | ✅ | `14` generation rules unchanged |
| Lore entries (all new content) | ✅ | §4 |
| Achievements (≥ 5) | ✅ | `16` §7 model |
| Map modifiers / endgame tiers | optional | existing systems, new data only |
| Code changes | ❌ | if needed → it is not a DLC, it is a framework release (§2.2 rule 2) |

### 5.2 Production pipeline per drop

```
pitch (1 page: premise, region, boss arc)
  → canon review gate (§8 N6/N7)
  → bible addendum draft
  → content authoring (areas/monsters/items/lore — all JSON, 18 §2.1 layout)
  → lint: L1–L4 + narrative rules (§9)
  → balance: simulate against ASSASSIN-B / ARCANIST-B (19 §2.1)
  → contentVersion bump + release notes
```

### 5.3 Candidate slate (illustrative — ordered after Core ships)

| Drop | Working title | Adds | Anchor |
|------|---------------|------|--------|
| Core | *The Sundering* | Acts 1–3, Warlord arc, 5 monsters, endgame loop | this doc §3 |
| DLC 1 | *Ashes Below* | expansion of the crypt/underdark region, chaos-origin arc, 1 new boss | M03 corruption thread |
| DLC 2 | *The Wardens' Return* | northward region, Warden faction arc, 1 new boss | Wardens (§3.3) |
| DLC 3 | *The Ember Gospel* | Choir heartland, anti-cult arc, 1 new boss | Choir (§3.3) |

> Slate order and titles are placeholders; the **anatomy (§5.1) and gates (§5.2) are
> binding**, the specific stories are not.

---

## 6. WRITING PIPELINE & STANDARDS

### 6.1 Deliverables checklist (every drop, Core or DLC)

- [ ] Bible chapter/addendum updated (`21`)
- [ ] Lore entries for **every** new area / monster / boss / Unique (+ Core coverage complete)
- [ ] All strings behind `Loc.Key()` — zero raw text in JSON (`17` §10)
- [ ] Word budgets met (§4.3)
- [ ] Glossary check against `01` Appendix A
- [ ] Originality/trademark check (§6.3)
- [ ] Canon review sign-off (§8 N6)

### 6.2 Entry template

```
ID:        LRE###
Kind:      Area | Monster | Boss | Item | Faction | LoreFragment | Tip
Name:      ≤ 60 chars
Body:      budget per §4.3; present tense, third person, concrete nouns
Unlock:    event + refId
Cross-refs: only ids that exist (18 §2.2)
```

### 6.3 Style rules

1. **Voice:** third person, present tense ("The ash still falls"), bleak but plain —
   no purple prose, no meta jokes in lore (UI/tooltips may be lighter). **Exception:**
   quoted fragments (kind `LoreFragment` / `Item`) may use their source's voice from
   the registry in `21` §13.1 (V1 liturgy, V2 record, V3 oral, V4 marginalia) — lint
   checks membership; narrative summaries always stay V0.
2. **Glossary first:** every term (Sundering, Veil, Choir, Wardens) is defined once in
   `21` and reused verbatim — no synonyms.
3. **Originality:** no proper nouns or coined terms from Path of Exile, Grim Dawn, or
   Last Epoch anywhere in shipped text (precedent: `R1` rename, Firestorm → Emberfall).
   Checked by grep in CI before release.
4. **Consistency with systems:** lore never promises a mechanic the game lacks (e.g. no
   "drink potions" flavor when flasks are rejected; DoT flavor matches `11` §6 types).
5. **Localization-ready:** English master only; every string a `Loc.Key()`; no
   concatenated sentences (word order must be translatable).

### 6.4 Review gates

| Gate | When | Who/what |
|------|------|----------|
| G1 Structure | pitch | plan matches §5.1 anatomy |
| G2 Canon | before authoring | no contradiction with `21`; id blocks respected |
| G3 Lint | CI | schema, budgets, Loc.Key coverage, trademark grep |
| G4 Balance | before release | `19` §8 matrix green for new content |
| G5 Sign-off | release | canon + style review recorded in `00` §6 version history |

---

## 7. PRODUCTION SCHEDULE (WAVES)

| Wave | Deliverable | Depends on | Acceptance |
|------|-------------|-----------|------------|
| **W0 — Narrative proof** (inside slice, `08` Phase 5) | Lore entries for the 3 slice areas, 5 monsters, 1 boss, 3 factions, 1 lore fragment (fallglass, `21` §8.5), 6 Unique flavor texts — **all drafted** in `21` §8.1–8.5 + §8.9; LoreEntry schema live in `18` | `18` pipeline | §8 N1–N4 green on slice content |
| **W1 — Core bible** (first post-slice wave) | ✅ delivered — `21_Narrative_Bible.md`: premise, timeline, factions, character sheets, Act 1–3 scripts | W0 | §8 N6 sign-off |
| **W2 — Core content** | Full Core lore coverage as acts expand beyond slice areas; NPC/warden dialogue framework; depth voice fragments LRE014–016 (`21` §8.6); area drafts AR04–AR08 LRE017–021 + resonance template LRE022 (`21` §8.7–8.8); full act order + boss arc seeds (`21` §7.4–7.5) | W1 | §8 N1–N5 for all Core ids |
| **W3+ — DLC batches** | One drop per §5.2 pipeline, in slate order (§5.3) | W2 | §8 N1–N7 per drop |

- Waves are **sequential for Core, parallelizable for DLC authoring** after W2.
- W0 is explicitly scoped small (≈ 15 entries) so the pipeline is proven *during* the
  slice, not after it — the same pattern as every other system in these docs
  (slice = vertical proof).

---

## 8. ACCEPTANCE CRITERIA

Authoritative for narrative work; mirrors into `10` §12.6 as content checks.

| ID | Criterion |
|----|-----------|
| N1 | Every area (`16`), monster/boss (`15`) and Unique (`14`) has ≥ 1 `LoreEntry` |
| N2 | 100 % of shipped strings behind `Loc.Key()`; zero raw prose in content JSON |
| N3 | All entries within word budgets (§4.3) |
| N4 | Originality check clean: zero PoE/GD/LE proper nouns in shipped text (grep, CI) |
| N5 | Save referencing absent DLC content loads with warnings, never crashes (`13` §4.3) |
| N6 | Canon review signed off for the drop (no contradictions with `21`) |
| N7 | Drop required **zero** changes to `00` decision log (D-G05 rule 3) |

---

## 9. VALIDATION TEST CASES

| # | Case | Expected |
|---|------|----------|
| T-LORE1 | Content set where MON003 has no lore entry | L4 lint fails CI, names the missing id |
| T-LORE2 | Codex entry of 120 words (budget 80) | lint failure with pointer to `bodyKey` |
| T-LORE3 | Entry references `LRE999` that does not exist | L2 cross-ref failure (`18` §4.1) |
| T-LORE4 | DLC1 file uses `LRE005` (Core block) | rejected — canon-protection rule (§4.2) |
| T-LORE5 | DLC1 file uses `AR10_` in a Core build without DLC | content skipped, save still loads (`13` §4.3) |
| T-LORE6 | Any `Loc.Key()` without a locale entry | key shown as fallback string; lint warns (never blank) |
| T-LORE7 | Shipped text contains a known trademarked proper noun | CI grep fails the release |
| T-LORE8 | Kill M01 first time | `MonsterKilled` event unlocks bestiary entry exactly once (`16` §7.3 rules) |

---

*Document maintained by development team. Created: 2026-11-13. Implements D-G05 of
`00_Index_and_Decision_Log.md`. Canon text lives in `21_Narrative_Bible.md`;
lore content lives in `Content/Lore/`.*
