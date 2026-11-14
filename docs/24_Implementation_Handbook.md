# IMPLEMENTATION HANDBOOK
## Next-Generation ARPG Framework

> **Authority:** New doc — closes the gap *no implementation guidance / no definition of
> done* in `00_Index_and_Decision_Log.md` §4. This file is the **how-to-build** companion:
> it maps every spec to code modules, fixes conventions, lists the non-negotiable rules
> (determinism, threading, ids, validation) and defines the Definition of Done for tasks.
> It changes nothing: every value it quotes comes from `00` (parameters), `10`
> (acceptance), `06A` + `11` (combat math). If this file disagrees with those, **they win**
> and this file is the one to fix.
>
> Companion docs: `25_Requirements_Traceability_Matrix.md` (decision → task → test) and
> `26_Content_Authoring_Cookbook.md` (how to author content files).

---

## TABLE OF CONTENTS

1. [Purpose & Audience](#1-purpose--audience)
2. [Reading Order](#2-reading-order)
3. [Spec → Module Map](#3-spec--module-map)
4. [Conventions](#4-conventions)
5. [Non-Negotiable Rules](#5-non-negotiable-rules)
6. [Determinism Playbook](#6-determinism-playbook)
7. [Content Pipeline Quick Path](#7-content-pipeline-quick-path)
8. [Definition of Done](#8-definition-of-done)
9. [Change Protocol](#9-change-protocol)
10. [Test-Id Conventions](#10-test-id-conventions)
11. [Pitfall Catalog (lessons from X01–X37)](#11-pitfall-catalog-lessons-from-x01x37)
12. [Slice Checklist](#12-slice-checklist)

---

## 1. PURPOSE & AUDIENCE

The document set (`00`–`26` + `R1`) says **what** to build. This handbook says **how to
build it without re-deriving decisions** — its job is to make implementation *fast and
correct*:

| Question you have | Go to |
|-------------------|-------|
| Which spec governs this code? | §3 |
| What naming/id/casing do I use? | §4 |
| What am I absolutely not allowed to do? | §5 |
| How do I keep the combat sim reproducible? | §6 |
| How do I add a content file? | `26` + §7 |
| When is my task finished? | §8 |
| How do I change a decision? | §9 |
| Which test id may I use? | §10, `25` §4 |
| Why did this keep breaking before? | §11 |

**Golden rule:** specs are the contract; code conforms to specs — never the reverse. A
code comment that disagrees with `00` is a defect, not a shortcut.

---

## 2. READING ORDER

### 2.1 First day (everyone)

1. `00` §1 (index) + §2 (all decisions — this is the whole parameter set)
2. `08` §2 (slice definition) + `10` §9 (slice acceptance)
3. This handbook §4–§6

### 2.2 By role

| Role | Read (in order) |
|------|-----------------|
| Combat/skill programmer | `06A` → `11` → `07` → `15` §7 → `19` §2–§3 → `25` (D-C rows) |
| Systems programmer (stats/progression) | `04` → `12` → `11` §1/§7 → `25` (D-P rows) |
| Content/data engineer | `05` → `18` → `26` → `00` §2.4 → `20` §2.3 (id blocks) |
| Level/map designer | `16` → `23` → `22` → `26` (area recipe) |
| Narrative designer | `21` (canon) → `20` (plan) → `26` (lore recipe) → `17` (how text shows) |
| UI programmer | `17` → `05` (tooltip data) → `11` (what numbers to show) |
| QA / acceptance owner | `10` → `25` §3–§4 → every spec's Test Cases section |
| Tech lead / reviewer | `00` → this handbook §8–§9 → `25` (coverage gaps) |

### 2.3 Per phase

Before starting a phase of `08`, read: the phase's task table (`08` §3–§9) → the
acceptance section of `10` → the matching rows of `25` → the owning specs' Test Cases
sections.

---

## 3. SPEC → MODULE MAP

Target layout (mirrors the `Files` column of `08` task tables; namespaces are the
contract between layers — `02` §3, `03` §2):

| Code module (namespace) | Owns | Spec authority | `08` tasks |
|--------------------------|------|----------------|------------|
| `Rpg.Core.Stats` | stat blocks, derived values, attribute scaling | `04`, `12`, `00` D-P05/P06 | 0.4 |
| `Rpg.Core.Modifiers` | modifier collection, Added/Increased/Reduced/More/Less groups | `11` §1, D-C03 | 0.5 |
| `Rpg.Core.Combat` | hit, crit, resist, pen, conversion, damage pipeline (D-C01 order) | `06A`, `11` §2 | 0.6, 1.1–1.6 |
| `Rpg.Core.Status` | ailments, DoT instances, snapshot, stacking (D-C11/C12/C13) | `11` §6 | 0.8, 1.7–1.8 |
| `Rpg.Core.Events` | combat events, trigger/proc budget & depth (D-C18) | `11` §8 | 0.7, 1.9 |
| `Rpg.Core.Skills` | `Execute(...)` pipeline, support composition, triggers | `07`, `05` §3–§4 | 2.x |
| `Rpg.Core.Progression` | XP curve, level-up rewards, passive points, spec points | `12` | 3.x |
| `Rpg.Core.Items` | affix generation, naming, equip rules, loot rolls | `14` §1–§6, D-I01–I04 | 4.x |
| `Rpg.Core.World` | maps, spawns, modifiers, transitions, achievements, acts | `16`, `23` | 5.x |
| `Rpg.Core.Save` | save format, versioning, migration, CRC | `13` | 3.x / 6.x |
| `Rpg.Simulator` | headless balance sim, `report.json` | `19` §8, `08` §10 | 0.9, 1.10, 6.x |
| `Rpg.Content` (`Schema/`) | JSON schemas + validator (L1–L4) | `05`, `18` §3–§4 | 0.2 |
| `Rpg.Godot` (adapters) | scene, input, rendering, UI — the **only** place `Godot.*` appears | `02` §3, `17` | 5.x |
| `Rpg.Tests` | unit/integration tests, fixtures, golden files | `25`, each spec's Test Cases | 0.10 |

**Layer rule:** `Rpg.Godot` depends on `Rpg.Core.*`; never the reverse. `Godot.Vector2`,
`Godot.Node`, `delta` time objects must not cross into core (`00` D-T04, defect X18).

---

## 4. CONVENTIONS

### 4.1 Code

| # | Convention | Source |
|---|------------|--------|
| N-1 | C# 12, .NET 8, nullable enabled; JSON = System.Text.Json with **snake_case** content files | `02` §2 |
| N-2 | Combat core is **synchronous** — `SkillResult Execute(...)`, no `async`/`Task` inside core | D-T02 |
| N-3 | Time = accumulated **game clock**; never `DateTime.UtcNow`, never engine wall time in core | D-T03, X16 |
| N-4 | Vectors in core = `System.Numerics.Vector2`; `Godot.Vector2` only in `Rpg.Godot` | D-T04, X18 |
| N-5 | Enums/tags use PascalCase (`AoECircle`, `Attack`, `Spell`); `requiredTags: ["All"]` is a wildcard that compatibility must special-case | D-T08, X12 |
| N-6 | Public constants for tunables live in `RuntimeConfig` — **no magic numbers in logic** (magic numbers only inside a documented formula) | `03` §5, D-T07 |
| N-7 | Doc references in comments cite document number + section: `` `11` §6.2 `` — never "§16" for a file named `16` | X36 |
| N-8 | Interfaces expose per-type stats (`GetResistance(DamageType)`, `Accuracy`, `Evasion`, `CritAvoidance`, `BlockChance`, `BlockEffectiveness`) — never a single `Resistance` float | D-T05, X19 |

### 4.2 Content & ids

| # | Convention | Source |
|---|------------|--------|
| N-9 | Ids come only from the owner's block in `20` §2.3 (`SKL###`, `SUP###`, `MON###`, `AR##`, `B##`, `UNI###`, `LRE###`, `ACH###`, `ACT##`, `MPD##`, `LTT###`/`LOT###`, `TRG###`, `STE###`, `BASE###`, `AFX###`) | `20` §2.3 |
| N-10 | **Human text never lives in data files** — every string field is a `Loc.Key()`; fallback = the key itself, never blank | `17` §10, T-LORE6 |
| N-11 | Never reuse a retired id; ids are permanent (saves and mods reference them) | `13` §4, `18` §6 |
| N-12 | DLC content uses **its owner's** id block only — Core blocks are read-only to DLC | D-G05, T-LORE4 |
| N-13 | Numeric balance values live in `19` (targets) and content files — **never** hard-coded in combat logic | `08` §3.3, D-P07 note |

### 4.3 Docs

| # | Convention | Source |
|---|------------|--------|
| N-14 | `00` wins on parameters; `10` wins on acceptance; `06A`+`11` win on combat math | D-G01, rule 1.3 |
| N-15 | New spec = next free number + a row in `00` §1.2 + D-G04 update | D-G04 |
| N-16 | Defects are registered in `00` §3 (X##), fixed in the owning file, then ticked | rule 1.4 |
| N-17 | Test ids are allocated per §10 of this file before writing tests | `25` §4 |

---

## 5. NON-NEGOTIABLE RULES

The rules a reviewer must reject a PR for. (Full decision set: `00` §2.)

| # | Rule | Decision |
|---|------|----------|
| K-1 | Damage pipeline follows D-C01 order exactly (Base → More/Less → Increased/Reduced → Conversion → Resistance → Penetration → Crit → Ailments → other additive) | D-C01/C02 |
| K-2 | Increased/Reduced **sum** into one additive group; More/Less **multiply individually** — never multiply two `Increased` | D-C03, X13 |
| K-3 | Crit multiplier 200 % for player **and** monsters; crit chance clamped 0–100 % | D-C04/C05 |
| K-4 | Resistance clamped per target kind: player [−50, +50], enemy [−50, +75]; penetration Phys 50 / other 75 | D-C07/C09, X22 |
| K-5 | DoT ticks at 60/s; Poison/Bleed/Burn stack as independent instances, Ignite is highest-only, Freeze/Shock/Stun single+refresh | D-C10/C11 |
| K-6 | DoT snapshots at application; first-applied instance gets kill credit; hit modifiers never touch a live instance | D-C12, T13/T20 |
| K-7 | DoT caps: 20 per target, 100 total; event budget 1000/tick, recursion depth 10, self-trigger < 0.1 s blocked | D-C13/C18 |
| K-8 | No `async` in combat core; single-threaded on main thread; game clock only | D-T01/T02/T03 |
| K-9 | `System.Numerics.Vector2` in core; no `Godot.*` outside adapters | D-T04, X18 |
| K-10 | No gold, no dodge roll, no flask, no skill points, no hard level gates in the slice | `00` §5, D-P03, `23` T-3 |
| K-11 | Every content file passes L1–L3 validation; CI runs L4 lints — a red lint blocks merge | `18` §4 |
| K-12 | All player-facing text through `Loc.Key()`; no raw strings in data | `17` §10 |
| K-13 | DLC = data-only; a DLC never edits `00`, combat formulas, schemas, or Core content | D-G05 |
| K-14 | Acceptance checkboxes in `10` are authoritative — summaries in `01`/`02`/`08` defer to it | rule 1.3, X30 |

---

## 6. DETERMINISM PLAYBOOK

Requirement: same seed + same inputs ⇒ identical outcomes — for replays, the balance
simulator (`19` §8, test B14) and save/load (`13`). Source: `11` §8.4 + D-T01…T04.

1. **One clock.** All timing (cooldowns, DoT ticks, respawn timers, AI delays) reads the
   accumulated game clock. Pausing the clock freezes everything (test A7, W3).
2. **One thread.** Combat executes synchronously on the main thread. Worker threads are
   allowed only for content load/validation (`18` §5) — they must never write combat state.
3. **One RNG.** A seeded `Xoshiro256++` owned by the combat core; the seed lives in the
   save (`13` §2). Never call `Random.Shared` / `System.Random` default / Godot's RNG in
   core. Order of consumption matters: roll in pipeline order, not dictionary order
   (iterate collections in a defined order).
4. **No wall time.** `DateTime.UtcNow`, `Stopwatch`, engine `delta` are banned in core —
   `delta` enters once, at the tick boundary, and becomes clock time.
5. **No hidden state.** Derived stats are recomputed, never stored (`13` test S2). DoT
   snapshots freeze values at application (K-6).
6. **Static world.** Scene geometry, palettes and props are static data — decoration never
   mutates collision or enters the sim (`22` L-4). Cosmetic destruction is post-slice.
7. **Prove it.** Every phase ships at least one determinism test: identical seed →
   identical outcome (T-B14 simulator, W12 spawns, A12 AI, I12 loot, S1 save round-trip).

**Definition of done for determinism:** a replay of 10 simulated minutes at fixed seed
produces a byte-identical event log (`19` §8 `report.json` pattern).

---

## 7. CONTENT PIPELINE QUICK PATH

Full pipeline: `18`. Schemas: `05` + `18` §3. Recipes with JSON: `26`.

```
author JSON → L1 schema → L2 cross-ref → L3 semantic   (load time / dev)
            → L4 lint in CI                             (build gate)
            → Loc.Key() strings resolved per locale      (17 §10)
```

| Level | When | Fails how | Examples |
|-------|------|-----------|----------|
| L1 Schema | load | file rejected + JSON pointer | missing `id`, bad enum |
| L2 Cross-ref | load | file rejected | skill → missing trigger, map → missing boss |
| L3 Semantic | load (dev) / disabled content (mod) | rejected or content skipped | `spawnBudget: 0`, Poison stacking mismatch (C6/C8) |
| L4 Lint | CI | **build fails** | counts vs D-N01, telegraph ≥ 400 ms (C16), orphan passive node (C9), scene sheet missing (T-SCENE1) |

Quick commands (names indicative — the pipeline lands with `08` task 0.2):

- `ContentValidator <contentDir>` → L1–L3 over every file, exit code ≠ 0 on error
- `Lint` (CI step) → L4 checks, including count gates vs `00` D-N01

Content counts the slice must satisfy (`00` D-N01): 10 skills, 12 supports, 40 passive
nodes, 30 items (6 weapon bases + 24 armor/jewelry), 5 monsters, 1 boss (3 phases,
5000 HP), 3 areas (AR01/AR02/AR03), 3 acts (ACT01–03).

---

## 8. DEFINITION OF DONE

A task from `08` is done when **all** boxes below are checked. Reviewers verify this
list; QA verifies §8.3.

### 8.1 Code DoD

- [ ] Implements the spec section(s) cited in the task — comment cites `` `doc` §x `` (N-7)
- [ ] Follows §5 non-negotiables (K-1…K-14) — no new defect class from §11
- [ ] Unit tests written with **allocated test ids** (§10, `25` §4) covering the happy
      path **and** at least one clamp/boundary case
- [ ] Combat/numeric code: 100 % coverage of its calculation paths (D-G03)
- [ ] No magic numbers for tunables (N-6); no wall-clock, no `async` in core (K-8)
- [ ] Solution builds with zero warnings; nullable clean

### 8.2 Content DoD (any JSON authoring — see `26`)

- [ ] L1–L3 validation passes locally
- [ ] Id from the correct owner block (`20` §2.3); no id collisions
- [ ] Every string is a `Loc.Key()` with a locale entry (or lint warning accepted)
- [ ] Cross-references exist (L2); counts still satisfy D-N01 (L4)
- [ ] New content type: schema row + validation rule added first

### 8.3 Acceptance DoD

- [ ] The matching `10` checkboxes for the phase are tickable with evidence
- [ ] Owning spec's Test Cases section: every listed case passes (or is marked blocked
      with a registered defect X## in `00` §3)
- [ ] Simulator matrix (`19` §8, B1–B19) still green for affected rows
- [ ] `25` updated if a decision, test id or task was added/changed
- [ ] No open 🔴/🟡 defect left behind the merge (X-register in `00` §3)

### 8.4 PR DoD

- [ ] Title cites task id from `08` (e.g. `1.4 critical system`)
- [ ] Description lists: spec sections, test ids added, acceptance boxes enabled
- [ ] Docs changed in the same PR (spec + `00` version row if parameters moved)

---

## 9. CHANGE PROTOCOL

Nothing may silently diverge from `00`. Pick the case:

| You want to… | Do this |
|--------------|---------|
| Change a **parameter** (a D-* value) | 1) Edit `00` §2 row (chosen value + notes) · 2) fix every spec that quoted the old value · 3) update tests that asserted it · 4) add a `00` §6 version row · 5) if it was a fix of a contradiction, register/tick an X in §3 |
| Change **acceptance** | Edit `10` only (it is authoritative); then align summaries in `01`/`02`/`08` (rule 1.3) |
| Change **combat math** | `06A` + `11` together; re-check `00` D-C rows; re-run `19` B1–B19; note impact in `25` §2 |
| Fix a **defect found in docs** | Register X## in `00` §3 → fix in the owning file → tick ✅ → version row |
| **Add a spec** | Next free number → write file → row in `00` §1.2 → D-G04 range update → gap row in §4 → version row |
| **Add content** | Follow `26` recipe; ids from `20` §2.3; never edit a Core block from DLC (K-13) |
| **Add a test** | Allocate id per `25` §4 (avoid collisions) → write case in the owning spec's Test Cases section → row in `25` §4 |
| Discover a **conflict between two specs** | `00` wins (D-G01). Register X##, fix the losing spec, tick |

**Rule of thumb:** every change PR touches `00` (at minimum a §6 version row) unless it
is a pure typo fix inside one file.

---

## 10. TEST-ID CONVENTIONS

### 10.1 Allocation

Test ids are **namespaced by owning document**. The registry (which id ranges are taken)
is `25` §4 — check it before minting an id.

| Namespace | Owner | Range (current) | Kind |
|-----------|-------|-----------------|------|
| `T#` | `11` combat formulas | T1–T21 | numeric unit |
| `P#` | `12` progression | P1–P9 | numeric unit |
| `S#` | `13` save/load | S1–S12 | integration |
| `I#` | `14` itemization | I1–I12 | generator |
| `A#` | `15` AI/boss | A1–A15 | behavior |
| `W#` | `16` world/encounter | W1–W13 | behavior |
| `U#` | `17` UI | U1–U14 | UI flow |
| `C#` | `18` pipeline | C1–C16 | validation |
| `B#` | `19` balance sim | B1–B19 | simulator matrix |
| `T-LORE#` | `20` | 1–8 | validation/lint |
| `T-CANON#` | `21` | 1–7 | canon lint/playtest |
| `E#`, `T-SCENE#` | `22` | E1–E9, T-SCENE1–8 | acceptance / playtest |
| `A#`, `T-ACT#` | `23` | A1–A10, T-ACT1–8 | acceptance / validation |
| `X##` | `00` §3 | X01–X37 | **defects**, not tests |
| `B##` | `21` §7.5 | B01–B06 | **boss ids**, not tests |
| `T#` | `21` §9 | T1–T10 | **story threads**, not tests |

### 10.2 Collisions — how to cite unambiguously

Three prefixes are overloaded across namespaces (`A#`: `15` vs `23`; `B#`: `19` vs boss
ids vs story threads; `T#`: `11` vs story threads). **Cite with the document:** in prose
write `11:T1` vs `21:T1`; in test code use the full prefixed name (`Combat_T18_DoTIncreased`
or `ACT_TACT3_SliceCompletion`). Never reference a bare id across documents.

### 10.3 Writing a test case

1. Put the case in the **owning spec's** Test Cases section (table: `# | Case | Expected`).
2. Expected results must be checkable (numbers, states, error messages) — no "works".
3. Numeric tests cite the formula and decision id (e.g. *"`170`, grouped — D-C03"*).
4. Register in `25` §4 with: id, owner doc, purpose, phase in `08`.
5. Coverage target: 90 %+ overall, **100 %** for combat & modifiers (D-G03).

---

## 11. PITFALL CATALOG (lessons from X01–X37)

Recurring defect classes from the full document review (`00` §3). Reviewers: check your
PR against this list.

| Class | Example | Prevention |
|-------|---------|------------|
| **Duplicate enum members** | `ItemSlot.Boots` twice (X01); Frozen listed twice (X25) | enums come from `04`; lint compiles every enum, lists values in docs |
| **Wrong-formula copy-paste** | `EHP => Health*(1+Mana*0.5)` (X02); `(1+Reduced)` increases damage (D-C02) | formulas only from `06A`/`11`; every formula has a numeric test (T-series) |
| **Impossible values at our cap** | "120 passive points" at level 80 (X27) | cross-check content counts vs D-P01/D-P02 (L4 lint) |
| **Examples that fail their own schema** | `"type": "FireResistance"` not in enum (X05) | schema examples are executed in CI (L1 over doc examples) |
| **Enum/tag drift between docs** | `AoECircle` vs `AoECircle` casing (D-T08) | single enum source `04`/`05`; D-T08 is canonical |
| **Missing fields a sibling spec uses** | `multihitCount` etc. absent from schema (X09) | schema is reviewed against `07` before implementation |
| **Semantically wrong glossary** | `Increased` defined as "More" (X11) | modifier vocabulary lives in D-C03 only |
| **Wall-clock in combat** | `DateTime.UtcNow` cooldowns (X16) | grep/CI rule: ban `DateTime`/`Stopwatch` in `Rpg.Core.*` |
| **Async across the combat boundary** | `Task` in core (X17) | CI rule: no `async`/`Task` in core; K-8 |
| **Godot types leaking into core** | `Godot.Vector2` in interfaces (X18) | analyzer/namespace check; D-T04 |
| **Single-float stats** | `Resistance` float with 6 types (X19) | D-T05 interface review checklist |
| **Self-contradicting stacking rules** | 3 definitions of DoT stacking (X20) | D-C11 is the only text; others quote it |
| **Broken example math** | conversion 50+50+50=150 (X21) | every worked example is a test (T3) |
| **Wrong clamp for target kind** | enemy clamped like player (X22) | T5/T6 assert per-kind clamps |
| **Research quoted as decision** | `06B`/`R1` advice adopted (X23/X24) | `06B`/`R1` are 📚 non-authoritative; cite `06A`/`11` |
| **Class relics in a classless game** | "Rangers" restrictions (X26) | D-I03 review of every requirement list |
| **Conflicting cross-doc values** | balance yardsticks wrong names (X31); tier base 4 vs 20 (X32); res cap text (X33) | `25` matrix — every parameter has one home; change one place |
| **Malformed cross-references** | "§14 §5.3", "§16" (X34/X36) | review: every `` `NN` §x `` resolves (§4.3 N-7) |
| **Schema/behavior mismatch** | unlock "on aggro" without `BossAggro` event (X37) | every unlock/trigger claim must name an enum value in the schema |
| **Editorial artifacts left in** | thinking-out-loud text (X35) | proofread pass; lint for "No:" / "TODO me" patterns |

---

## 12. SLICE CHECKLIST

Quick reference — the whole vertical slice, by `08` phase. Authoritative acceptance:
`10`; counts: D-N01; ids: `20` §2.3.

| Phase | Deliver | Key DoD evidence |
|-------|---------|------------------|
| 0 Foundation | solution, schemas, interfaces, stat+modifier engine, simulator, tests | content validates; damage matches `11`; 90 %+ coverage |
| 1 Combat Core | hit/crit/res/pen/status/DoT/events | T1–T21 green; D-C01 order; determinism smoke test |
| 2 Skill Engine | `Execute` pipeline, supports, triggers, 10 skills + 12 supports | compatibility incl. wildcard `All` (D-T08); trigger budget tests |
| 3 Progression | XP, level-up, passives (40 pts), attributes (237), respec, save/load | P1–P9, S1–S12; B10/B11 targets |
| 4 Itemization | 30 items, affixes 3/4/4, loot tables, uniques | I1–I12; D-I01 counts; B12/B13 |
| 5 Playable | Godot shell: controller, AI, boss 3 phases, map, UI | A1–A15, W1–W13, U1–U14; `10` §7 boxes; `22`/`23` checks |
| 6 Endgame | modifiers, tiers, achievements, integration | W7–W11, B14–B19; `10` §8 boxes |

**Slice exit:** all `10` §9 boxes ticked, D-N01 counts verified by L4 lint, simulator
matrix (`19` §8) green, zero open defects in `00` §3.

---

*Document maintained by development team. Created: 2026-11-14. Closes the implementation-
guidance gap of `00_Index_and_Decision_Log.md` §4. Traceability: `25`. Content recipes:
`26`. Source of truth: `00` (parameters), `10` (acceptance), `06A` + `11` (combat math).*
