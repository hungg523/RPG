# REQUIREMENTS TRACEABILITY MATRIX
## Next-Generation ARPG Framework

> **Authority:** New doc — closes the gap *no decision → task → test traceability* in
> `00_Index_and_Decision_Log.md` §4. Every decision (D-*) in `00` §2 is mapped to the
> spec section that details it, the `08` task that implements it, and the test(s) that
> prove it. Acceptance criteria from `10` are mapped the same way. This file is a
> **derived view**: it owns no values — when `00`, `10`, `06A`/`11` or a spec changes,
> this matrix is updated in the same PR (change protocol: `24` §9).

---

## TABLE OF CONTENTS

1. [How to Use This Matrix](#1-how-to-use-this-matrix)
2. [Decision → Spec → Task → Test](#2-decision--spec--task--test)
   - 2.1 [Combat D-C01–C22](#21-combat-d-c01c22)
   - 2.2 [Progression D-P01–P08](#22-progression-d-p01p08)
   - 2.3 [Items D-I01–I05](#23-items-d-i01i05)
   - 2.4 [Content D-N01–N05](#24-content-d-n01n05)
   - 2.5 [Technical D-T01–T11](#25-technical-d-t01t11)
   - 2.6 [Process D-G01–G05](#26-process-d-g01g05)
3. [Acceptance → Spec → Test](#3-acceptance--spec--test)
4. [Test-Id Registry](#4-test-id-registry)
5. [Coverage Gaps & Rules](#5-coverage-gaps--rules)

---

## 1. HOW TO USE THIS MATRIX

- **Column meanings:** *Decision* = id in `00` §2 · *Spec* = document + section that
  defines the behavior · *Task* = `08` task id that builds it · *Test* = test ids that
  verify it (see §4 for the namespace).
- **Reading a row:** "D-C01 is specified in `06A` §2.1 / `11` §2, built by task 1.x, and
  proven by T1–T3 (pipeline order cases)."
- **Adding a decision:** add the row here in the same PR as the `00` §2 edit. A decision
  with an empty *Test* column is a coverage gap — §5 lists the standing rules.
- **No value lives here.** If a number in a test's expected result disagrees with `00`,
  `00` wins and this row's test must be fixed (`24` §9).

---

## 2. DECISION → SPEC → TASK → TEST

### 2.1 Combat D-C01–C22

| Decision | Spec (defines it) | `08` task | Test(s) |
|----------|-------------------|-----------|---------|
| D-C01 damage order | `06A` §2.1 · `11` §2.1 (pipeline) | 0.6, 1.1–1.6 | T1–T6, T18 (order-sensitive cases) |
| D-C02 damage formula | `06A` §2.2 · `11` §2.2 | 0.6 | T1, T2, T4–T6 |
| D-C03 modifier modes | `11` §1.1 (groups) · `05` §8 (schema) | 0.4, 0.5 | T1, T2, T18, T19 |
| D-C04 crit 200 % | `11` §4.1 · `06A` §3.1 | 1.4 | T10 (crit math), `19` B4–B6 |
| D-C05 crit chance | `11` §4.2 | 1.4 | T10 |
| D-C06 crit avoidance | `11` §4.3 | 1.4 | T10 |
| D-C07 res caps per kind | `11` §5.2 · `06A` §3.2 | 1.5 | T4, T5, T6 |
| D-C08 res formula | `11` §5.1 | 1.5 | T4–T6 |
| D-C09 penetration caps | `11` §5.3 · `06A` §3.3 | 1.6 | T4 |
| D-C10 DoT 60/s | `11` §6.1 · `00` D-T07 (tick rate) | 0.8, 1.8 | `19` B16–B18 (tick behavior) |
| D-C11 DoT stacking | `11` §6.4 · `06A` §2.4 | 0.8, 1.8 | T11, T12, T21 |
| D-C12 snapshot & kill credit | `11` §6.5 | 0.8, 1.8 | T13, T14, T20, `19` B18 |
| D-C13 DoT limits | `11` §6.6 · `00` D-T07 | 0.8, 1.8 | limit test (20/target, 100 total) |
| D-C14 hit chance (spells always hit) | `11` §3.1 · `06A` §1 | 1.3 | T7, T8 |
| D-C15 block | `11` §3.2 | 1.5 (block with res) | T9 |
| D-C16 conversion | `06A` §2.5 · `11` §2.3 | 0.6, 1.6 | T3 |
| D-C17 no vulnerable (slice) | `06A` §4 note · `15` §7.4 (boss only) | 5.x (boss) | A9–A11 (boss immunity windows) |
| D-C18 trigger limits | `11` §8.1–8.3 · `05` trigger schema | 0.7, 1.9 | T15, T16 |
| D-C19 DoT formula & ailment % | `11` §6.2 · `19` §2.5 (values) | 0.8, 1.8 | T18, T19, T22, `19` B16–B17 |
| D-C20 `DamageOverTime` group | `11` §6.2 · `05` §8 | 0.5, 1.8 | T18 (groups separate) |
| D-C21 resource regen & OOC sustain | `11` §4.6 · `19` §4.3 | 1.7, 2.x | T24 (OOC recovery ≤ 17 s) |
| D-C22 `Attack` weapon scaling (`SKL006`/`SKL008`) | `01` §5.2 · `05` §3.1 · `08` App. A.1 | 2.x | T7, T8 (Accuracy/Evasion + weapon multiplier) |

### 2.2 Progression D-P01–P08

| Decision | Spec | `08` task | Test(s) |
|----------|------|-----------|---------|
| D-P01 max level 80 | `12` §1.1 · `19` §5 | 3.x | P4, P8, `19` B10 |
| D-P02 passive points 40 | `12` §4.1 | 3.x | P4, P5, P6, `19` B11 |
| D-P03 no skill points | `12` §4.4 · `01` §7.3 (removed) | 3.x | P4 (no skill pool), U5 |
| D-P04 spec points 70 (accrual only) | `12` §5 | 3.x | P4 |
| D-P05 +3 attributes/level | `12` §3.1 | 3.x | P2, P4 (237 @ 80) |
| D-P06 level-up rewards | `12` §2 | 3.x | P2, P3 |
| D-P07 XP `round(100×L^1.8)` | `12` §1.2 · `19` §5.1 (target) | 3.x | P1–P3, `19` B10 |
| D-P08 Energy vs ES | `11` §7.3 (EHP) · `07` §8.1 · `12` §3.2 | 2.x, 3.x | T17 (EHP), `19` B7 |

### 2.3 Items D-I01–I05

| Decision | Spec | `08` task | Test(s) |
|----------|------|-----------|---------|
| D-I01 affix counts 3/4/4 & tier caps | `14` §2 · `05` §5 | 4.x | I1, I2, `19` B12–B13 |
| D-I02 naming pattern | `14` §4 | 4.x | I8 |
| D-I03 10 slots, classless | `14` §5.1 · `04` §2.3 | 4.x | I9, I10, U2, U3 |
| D-I04 30 item definitions | `14` §8 · `08` Appendix A | 4.x (content) | L4 count lint vs D-N01 |
| D-I05 socket-on-skill canonical | `14` §1.3 · `17` §2.5 | 2.x, 4.x | U4, L1 schema lint (0 sockets on gear) |

### 2.4 Content D-N01–N05

| Decision | Spec | `08` task | Test(s) |
|----------|------|-----------|---------|
| D-N01 slice & core content counts | `01` §10 · `08` App. A · `16` §1.2, §8 | all phases (content) | L4 count lint; `10` §12 content acceptance; W10 |
| D-N02 support display names | `01` §5.3 · `05` §4.2 | 2.x (content) | L1/L4 lint; `10` §12 |
| D-N03 Acid & Chaos core | `06A` (6 types) · `05` §3 (tags) | 0.6, 2.x | T18-style per-type case; 10 skills cover 6 types |
| D-N04 boss 5000 HP, 3 phases | `15` §7 · `06A` §4.3 | 5.x (boss AI) | A8–A11, `19` B4–B6/B8 |
| D-N05 boss loot (1 Unique + 3 Rare + 1 Gem) | `14` §6 · `15` §7.5 · `16` §7 · `18` §3.5 | 4.x, 5.x | I7, W8 |

### 2.5 Technical D-T01–T11

| Decision | Spec | `08` task | Test(s) |
|----------|------|-----------|---------|
| D-T01 single-threaded core | `03` §6 (updated) · `11` §8.4 | 0.x, 1.x | code review gate; A13 (perf) |
| D-T02 synchronous API | `07` §6 · `03` §4 | 2.x | compile-time (no Task in core); T15/T16 |
| D-T03 game clock | `11` §8.4 · `13` §2 | 0.x, 1.x | A7, W3, S1 (clock in save) |
| D-T04 `System.Numerics.Vector2` | `02` §3 · `03` §4 | 0.3 | namespace lint (no `Godot.*` in core) |
| D-T05 per-type combat surface | `03` §4.2 (updated) · `04` | 0.3, 1.1 | compile; T4–T6 (per-type res) |
| D-T06 EHP formula | `11` §7.1 | 1.x | T17, `19` B7 |
| D-T07 runtime config caps | `03` appendix (updated) | 0.x | T15, T16, D-C13 limit test, A13 |
| D-T08 enum/tag casing + `All` wildcard | `04` §2 · `05` §3 · `07` §5.3 | 0.2, 2.x | U7 (wildcard), L1 lint |
| D-T09 perf minimums vs targets | `02` §6 · `10` §9.4 | 5.x, 6.x | A13, `19` B15, `10` §9.4 measurement |
| D-T10 2D isometric world scale & physics layers | `01` §11.1 · `15` §8 · `22` §2.1 | 5.x | T-SCENE1–8; `Node2D`/`NavigationRegion2D` `1m = 64px` |
| D-T11 `string` content IDs vs `Guid` runtime IDs | `03` §4.3 · `04` §2.4 · `13` §2.1 · `05`/`18` | 0.x, 3.x | L1/L2 validation; S1–S12 |

### 2.6 Process D-G01–G05

| Decision | Spec | Where enforced | Test/Check |
|----------|------|----------------|------------|
| D-G01 source of truth | this matrix's header; `00` §1.3 | review (`24` §9) | conflict → X-register |
| D-G02 timeline ≈ 20 weeks | `08` §11 · `09` §6.3 | planning | milestone review M1–M7 |
| D-G03 coverage 90 %+ / 100 % combat | `10` §10.1 · `08` §10 | CI coverage gate | coverage report per PR |
| D-G04 numbering `00`–`26`+`R1` | `00` §1.2 · `24` N-15 | doc review | index check (a new spec updates the range in the same PR) |
| D-G05 Core + DLC model | `18` §6 · `20` §2 · `21` §11 | content validation | T-LORE4, T-LORE5, T-ACT4, `13` §4.3 |

---

## 3. ACCEPTANCE → SPEC → TEST

Authoritative source: `10`. This maps each phase's acceptance block to the specs that
define it and the tests that demonstrate it (summary checklists in `01`/`02`/`08` defer
to `10` — rule 1.3).

| `10` section | Governing specs | Primary tests / evidence |
|--------------|-----------------|--------------------------|
| §2 Phase 0 | `05`, `11` §1–§5, `04`, `08` §3 | T1–T10, T17; content validates (L1–L3); coverage ≥ 90 % (D-G03) |
| §3 Phase 1 | `06A`, `11`, `15` §7 | T1–T21; `19` B1–B6 (yardsticks) |
| §4 Phase 2 | `07`, `05` §3–§4, `11` §8 | T15, T16; compatibility incl. `All` (D-T08); 10 skills + 12 supports validate |
| §5 Phase 3 | `12`, `13` | P1–P9, S1–S12; `19` B10, B11 |
| §6 Phase 4 | `14`, `05` §5, `18` §3.3–3.5 | I1–I12; `19` B12, B13; D-I04 count lint |
| §7 Phase 5 | `15`, `16`, `17`, `22`, `23` | A1–A15, W1–W13, U1–U14, T-SCENE1–8, T-ACT1–8; playtest boxes |
| §8 Phase 6 | `16` §4–§7, `13`, `19` | W4–W11, S1–S12, B14–B19 |
| §9.1–9.3 slice completeness | all specs + `00` D-N01 | L4 count lint; `10` §12 content acceptance |
| §9.2 build archetypes | `19` §2 (ASSASSIN-B / ARCANIST-B) | B1–B6, B16, B17 |
| §9.4 performance | `03`, `00` D-T09 | A13, B15, `10` §9.4 measurement |
| §9.5 exit criteria | everything above | all green, zero open X-defects (`00` §3) |
| §10 technical acceptance | `02`, `03`, `05` | compile gates, schema validation, coverage |
| §11 architecture acceptance | `02`, `03`, `04` | layer rule (no `Godot.*` in core), interface review |
| §12 content acceptance | `01` §10, `08` App. A, `00` D-N01 | count lints; W10; content validator run |

Cross-cutting acceptance additions (per phase): act flow & scene sheets (`23`/`22`,
added to `10` §7.1/§7.3), narrative canon (`21` acceptance B1–B7 → T-CANON1–7).

---

## 4. TEST-ID REGISTRY

**Collision rule:** three prefixes are overloaded across documents (`A#`, `B#`, `T#`).
Always cite tests as `doc:id` in prose (`11:T18`, `23:T-ACT3`) and use fully prefixed
names in code (`Combat_T18_…`). Mint new ids only from an owner row below.

| Namespace | Owner doc | Range | Current max | Purpose | `08` phase home |
|-----------|-----------|-------|-------------|---------|-----------------|
| `T#` | `11` combat formulas | T1–T24 | **T24** | numeric pipeline, conversion, regen cases | 0–1 |
| `P#` | `12` progression | P1–P9 | **P9** | progression unit | 3 |
| `S#` | `13` save/load | S1–S12 | **S12** | save integration | 3, 6 |
| `I#` | `14` itemization | I1–I12 | **I12** | generator/loot | 4 |
| `A#` | `15` AI/boss | A1–A15 | **A15** | AI & boss behavior | 5 |
| `W#` | `16` world/encounter | W1–W13 | **W13** | spawns/mods/tiers/achievements | 5–6 |
| `U#` | `17` UI | U1–U14 | **U14** | UI flows | 5 |
| `C#` | `18` pipeline | C1–C16 | **C16** | validation/hot-reload | 0, 6 |
| `B#` | `19` balance sim | B1–B19 | **B19** | simulator matrix | 0, 1, 6 |
| `T-LORE#` | `20` story plan | 1–8 | **8** | lore validation | content |
| `T-CANON#` | `21` narrative bible | 1–7 | **7** | canon lint/playtest | content |
| `E#` | `22` environment | E1–E9 | **E9** | scene acceptance | 5 |
| `T-SCENE#` | `22` environment | 1–8 | **8** | scene validation/playtest | 5 |
| `A#` | `23` act mechanics | A1–A10 | **A10** | act acceptance | 5 |
| `T-ACT#` | `23` act mechanics | 1–8 | **8** | act validation | 5 |
| `X##` | `00` §3 defects | X01–X55 | **X55** | defect register (not tests) | — |
| `B##` | `21` §7.5, `15` §7.6 bosses | B01–B06, SB01–SB02 | **B06 / SB02** | boss & sub-boss ids (not tests) | 5 |
| `T#` threads | `21` §9 | T1–T10 | **T10** | story threads (not tests) | content |

> **Note:** `H#` in `00` §4 are **gap** ids, not test ids — never cite them as tests.
> A *new* functional test with no natural owner document joins the owning spec's
> namespace (e.g. `T22+` only if `11` grew; otherwise prefer a prefixed namespace like
> `T-ACT#` to avoid the bare-letter collisions above).

---

## 5. COVERAGE GAPS & RULES

### 5.1 Standing rules

| # | Rule |
|---|------|
| R-1 | Every D-* decision in `00` §2 has ≥ 1 row in §2 of this file |
| R-2 | Every decision row has ≥ 1 test (or an explicit "lint/review-only" note) — a decision with no verification is a gap, logged below |
| R-3 | Every test id in a spec's Test Cases section appears in §4 (registry) |
| R-4 | Acceptance blocks in `10` map to tests (§3) — a checkbox without evidence does not count as done (`24` §8.3) |
| R-5 | Changes to `00`/`10`/`06A`/`11` update this file in the same PR |

### 5.2 Known coverage gaps (standing)

| Gap | Status | Plan |
|-----|--------|------|
| D-T01/T04 verified by **review + arch-guard** | active | enforced by `tools/arch-guard.ps1` and `.github/workflows/ci.yml` |
| D-G02/D-G03 are **process** checks | active | milestone review + automated test/validation gates in `.github/workflows/ci.yml` |
| Art/audio criteria (`22`) are **playtest-graded** (E3/E4/E6) | accepted | manifest integrity enforced by `tools/generate_original_assets.py --verify`; visual playtest remains manual |
| `10` §9.4 perf numbers measured on target hardware | active | deterministic baseline locked in `tests/perf-baseline.json` (`ee99ea8a3792eea8`) and verified via `--validate --perf-probe --compare` and `PerfProbeTests` |
| Persistence migrations & schema integrity | active | EF Core `8.0.11` SQLite Migrations verified by `DatabaseMigrationTests` (`Rpg.Api.Tests`) |
| Localization coverage beyond `Loc.Key()` fallback (T-LORE6) | active | unified bilingual runtime locales served from `data/locales/{en,vi}.json` |

*No decision is currently without a verification path. When this changes, add the row
here first, then the test (`24` §9).*

---

*Document maintained by development team. Created: 2026-11-14. Closes the traceability gap
of `00_Index_and_Decision_Log.md` §4. Derived view of `00` (decisions), `10` (acceptance),
`08` (tasks) and the per-spec test sections. Conventions: `24` §10. Content recipes: `26`.*
