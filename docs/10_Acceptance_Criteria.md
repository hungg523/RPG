# ACCEPTANCE CRITERIA
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Overview](#1-overview)
2. [Phase 0 Acceptance Criteria](#2-phase-0-acceptance-criteria)
3. [Phase 1 Acceptance Criteria](#3-phase-1-acceptance-criteria)
4. [Phase 2 Acceptance Criteria](#4-phase-2-acceptance-criteria)
5. [Phase 3 Acceptance Criteria](#5-phase-3-acceptance-criteria)
6. [Phase 4 Acceptance Criteria](#6-phase-4-acceptance-criteria)
7. [Phase 5 Acceptance Criteria](#7-phase-5-acceptance-criteria)
8. [Phase 6 Acceptance Criteria](#8-phase-6-acceptance-criteria)
9. [Vertical Slice Acceptance Criteria](#9-vertical-slice-acceptance-criteria)
10. [Technical Acceptance](#10-technical-acceptance)
11. [Architecture Acceptance](#11-architecture-acceptance)
12. [Content Acceptance](#12-content-acceptance)

---

## 1. OVERVIEW

This document defines the acceptance criteria for each phase of the ARPG framework development. Each phase must meet its acceptance criteria before proceeding to the next phase.

**Key Principles:**
- All acceptance criteria must be met to proceed
- Criteria are objective and verifiable
- Test results must be documented
- Performance metrics must be met

---

## 2. PHASE 0 ACCEPTANCE CRITERIA

### 2.1 Foundation Requirements

**Must Have:**
- [ ] Project structure created and organized
- [ ] All JSON schemas defined and documented
- [ ] Base interfaces implemented
- [ ] Stat system functional
- [ ] Modifier engine functional
- [ ] Combat simulator running
- [ ] Unit tests written (90%+ coverage)

### 2.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Unit Test Coverage | 90%+ | Code coverage tool |
| Build Time | < 1 minute | Build timing |
| Schema Validation | 100% | Validation tool |
| No Hardcoded Content | 0% | Code review |

### 2.3 Combat Simulator Requirements

**Must Demonstrate:**
- [ ] Damage calculation correct
- [ ] Resistance calculation correct
- [ ] Critical hit calculation correct
- [ ] DoT application correct
- [ ] DoT damage formula & ailment percentages match `11` §6.2 (**D-C19/D-C20**, tests T18–T21)
- [ ] Event firing correct
- [ ] No trigger loops

### 2.4 Test Results

**Required:**
- [ ] Unit test report with 90%+ coverage
- [ ] Combat simulator test results
- [ ] Performance baseline
- [ ] Memory usage baseline

### 2.5 Phase 0 Exit Criteria

**All of the following must be true:**
- [ ] All unit tests passing
- [ ] Combat simulator functional
- [ ] No hardcoded content values
- [ ] Content validates against schema
- [ ] Performance within targets
- [ ] All documentation complete

---

## 3. PHASE 1 ACCEPTANCE CRITERIA

### 3.1 Combat Core Requirements

**Must Have:**
- [ ] Hit confirmation system
- [ ] Critical hit system
- [ ] Resistance system
- [ ] Penetration system
- [ ] Status effect system
- [ ] DoT system (formula `11` §6.2, stacking `D-C11`, snapshot & kill credit `D-C12`)
- [ ] Combat event system

### 3.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Hit Accuracy | 100% | Test cases |
| Critical Chance | 0-100% | Random test |
| Resistance Range | Player −50…+50, Enemy −50…+75 (`D-C07`) | Clamp test [X33 fixed: said −50…+50 for all] |
| DoT Tick Rate | 60 ticks/sec | Profiler |
| DoT Formula | matches `11` §6.2 (D-C19/D-C20) | Tests T18–T21 |
| Event Budget | 1000/tick | Code check |

### 3.3 Combat Simulator Requirements

**Must Demonstrate:**
- [ ] Full combat simulation
- [ ] Hit/dodge mechanics
- [ ] Critical hits
- [ ] Resistance calculations
- [ ] Status effects
- [ ] DoT application
- [ ] Event triggers
- [ ] No infinite loops

### 3.4 Test Results

**Required:**
- [ ] Combat simulation test results
- [ ] Stress test results (100+ entities)
- [ ] DoT memory leak test
- [ ] Performance metrics

### 3.5 Phase 1 Exit Criteria

**All of the following must be true:**
- [ ] All combat features working
- [ ] No trigger loops
- [ ] Events fire in correct order
- [ ] Performance within targets
- [ ] No memory leaks
- [ ] All documentation complete

---

## 4. PHASE 2 ACCEPTANCE CRITERIA

### 4.1 Skill Engine Requirements

**Must Have:**
- [ ] Skill loading from JSON
- [ ] Support gem system
- [ ] Skill compatibility checking
- [ ] Skill composition
- [ ] Resource management
- [ ] Cooldown system
- [ ] Targeting system
- [ ] Trigger/proc system

### 4.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Skill Load Time | < 100ms | Load test |
| Support Compatibility | 100% | Test cases |
| Resource Check | 100% | Test cases |
| Cooldown Accuracy | ±0.1s | Timing test |
| Target Selection | Correct | Test cases |

### 4.3 Combat Simulator Requirements

**Must Demonstrate:**
- [ ] Skill execution in simulator
- [ ] Support gem application
- [ ] Resource cost deduction
- [ ] Cooldown application
- [ ] Target selection
- [ ] Trigger procs
- [ ] Skill effects

### 4.4 Test Results

**Required:**
- [ ] Skill loading test results
- [ ] Support compatibility test results
- [ ] Resource/Cooldown test results
- [ ] Trigger proc test results

### 4.5 Phase 2 Exit Criteria

**All of the following must be true:**
- [ ] All skills load from JSON
- [ ] All supports apply correctly
- [ ] Resources/cooldowns work
- [ ] No infinite trigger loops
- [ ] Performance within targets
- [ ] All documentation complete

---

## 5. PHASE 3 ACCEPTANCE CRITERIA

### 5.1 Progression Requirements

**Must Have:**
- [ ] Attribute system
- [ ] Passive tree system
- [ ] Specialization system
- [ ] Level/experience system
- [ ] Save/load system

### 5.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Attribute Application | 100% | Test cases |
| Passive Tree | 40 nodes | Count check |
| Leveling | Correct | Test cases |
| Save/Load | 100% | Save/load test |
| Data Integrity | 100% | Load test |

### 5.3 Progression Simulator Requirements

**Must Demonstrate:**
- [ ] Character creation
- [ ] Attribute allocation
- [ ] Passive tree navigation
- [ ] Passive selection
- [ ] Leveling up
- [ ] Save/load character

### 5.4 Test Results

**Required:**
- [ ] Character creation test results
- [ ] Passive tree test results
- [ ] Save/load test results
- [ ] Data integrity test results

### 5.5 Phase 3 Exit Criteria

**All of the following must be true:**
- [ ] All 40 passive nodes in tree
- [ ] Character progression working
- [ ] Save/load functional
- [ ] No data corruption
- [ ] Performance within targets
- [ ] All documentation complete

---

## 6. PHASE 4 ACCEPTANCE CRITERIA

### 6.1 Itemization Requirements

**Must Have:**
- [ ] Item system
- [ ] Affix generation
- [ ] Equipment system
- [ ] Inventory system
- [ ] Loot generation

### 6.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Item Generation | 30+ items | Count check |
| Affix Generation | Correct | Test cases |
| Equipment | 100% | Test cases |
| Inventory | 100% | Test cases |
| Loot Generation | Varied | Test cases |

### 6.3 Item Simulator Requirements

**Must Demonstrate:**
- [ ] Item generation
- [ ] Affix application
- [ ] Equipment/unequip
- [ ] Inventory management
- [ ] Loot drops

### 6.4 Test Results

**Required:**
- [ ] Item generation test results
- [ ] Affix test results
- [ ] Equipment test results
- [ ] Inventory test results

### 6.5 Phase 4 Exit Criteria

**All of the following must be true:**
- [ ] 30+ items generatable
- [ ] Affix system working
- [ ] Equipment functional
- [ ] Inventory working
- [ ] Loot generation working
- [ ] All documentation complete

---

## 7. PHASE 5 ACCEPTANCE CRITERIA

### 7.1 Playable Integration Requirements

**Must Have:**
- [ ] Player controller
- [ ] Enemy AI
- [ ] Boss AI (3 phases)
- [ ] Map system
- [ ] Combat integration
- [ ] Skill execution in-game
- [ ] Act flow & gates per `23` (ACT01–ACT03, `ExitReached` completion in the slice)
- [ ] Area scenes match their `22` scene sheet (tileset, signature vignette, motif placement)

### 7.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Player Movement | Smooth | Playtest |
| Enemy AI | Functional | Playtest |
| Boss Phases | 3 phases | Boss test |
| Combat | Playable | Playtest |
| Skills | Castable | Playtest |

### 7.3 Playable Game Requirements

**Must Demonstrate:**
- [ ] Player can move around map
- [ ] Player can cast skills
- [ ] Player can attack enemies
- [ ] Enemies attack player
- [ ] Boss has 3 phases
- [ ] Combat is responsive
- [ ] Skills have effects
- [ ] Telegraph vs ambience colors readable per `22` §6.1 (T-SCENE4)

### 7.4 Test Results

**Required:**
- [ ] Playtest results
- [ ] Combat integration test results
- [ ] Boss encounter test results
- [ ] Performance during gameplay

### 7.5 Phase 5 Exit Criteria

**All of the following must be true:**
- [ ] Game is playable
- [ ] Combat is responsive
- [ ] Boss has 3 phases
- [ ] Skills work in-game
- [ ] Performance acceptable
- [ ] All documentation complete

---

## 8. PHASE 6 ACCEPTANCE CRITERIA

### 8.1 Endgame Requirements

**Must Have:**
- [ ] Endgame map
- [ ] Map modifiers
- [ ] Endgame loot
- [ ] Complete save/load
- [ ] Achievement system

### 8.2 Technical Requirements

| Requirement | Target | Measurement |
|-------------|--------|-------------|
| Endgame Map | Functional | Playtest |
| Map Modifiers | 5+ modifiers | Count check |
| Endgame Loot | Better than normal | Test cases |
| Save/Load | Complete | Save/load test |
| Achievements | 10+ achievements | Count check |

### 8.3 Endgame Requirements

**Must Demonstrate:**
- [ ] Endgame map playable
- [ ] Map modifiers apply
- [ ] Better loot drops
- [ ] Save/load complete
- [ ] Achievements track

### 8.4 Test Results

**Required:**
- [ ] Endgame playtest results
- [ ] Map modifier test results
- [ ] Save/load test results
- [ ] Achievement test results

### 8.5 Phase 6 Exit Criteria

**All of the following must be true:**
- [ ] Endgame playable
- [ ] Map modifiers working
- [ ] Save/load complete
- [ ] All features functional
- [ ] Performance acceptable
- [ ] All documentation complete

---

## 9. VERTICAL SLICE ACCEPTANCE CRITERIA

### 9.1 Complete Requirements

**Must Have (All Items):**
- [ ] 1 playable character
- [ ] 2 build archetypes playable
- [ ] 10 Active Skills
- [ ] 12 Support Gems
- [ ] 40 Passive Nodes
- [ ] 30 Equipment Items
- [ ] 5 Monster Types
- [ ] 1 Boss with 3 phases
- [ ] 1 Campaign Area
- [ ] 1 Dungeon
- [ ] 1 Endgame Map
- [ ] Inventory system
- [ ] Equipment system
- [ ] Loot system
- [ ] Progression system
- [ ] Save/Load system

### 9.2 Build Archetype Requirements

**Poison Assassin:**
- [ ] Can use Chaos damage skills
- [ ] DoT skills functional
- [ ] DoT share of boss DPS ≥ 45 %, 6–10 concurrent instances (`19` §2.5, sim B16)
- [ ] Critical hits working
- [ ] Viable build (can defeat boss)

**Elemental Arcanist:**
- [ ] Can use Elemental damage skills
- [ ] AoE skills functional
- [ ] Crowd control working
- [ ] Viable build (can defeat boss)

### 9.3 Data-Driven Requirement

**Must Demonstrate:**
- [ ] Can change build by editing JSON
- [ ] No code changes needed for content
- [ ] Content validates before load
- [ ] Invalid content rejected

### 9.4 Performance Requirements

| Metric | Target | Measurement |
|--------|--------|-------------|
| FPS | 60 | Profiler |
| Memory | < 500MB | Profiler |
| Combat Tick | < 1ms | Profiler |
| Entity Count | 100+ | Stress test |
| DoT Count | 50+ | Stress test |

### 9.5 Vertical Slice Exit Criteria

**All of the following must be true:**
- [ ] All 10 active skills implemented
- [ ] All 12 support gems implemented
- [ ] All 40 passive nodes in tree
- [ ] All 30 items generatable
- [ ] All 5 monster types functional
- [ ] Boss with 3 phases working
- [ ] Both builds can defeat boss
- [ ] Game is fully playable
- [ ] Performance targets met
- [ ] Data-driven content proven

---

## 10. TECHNICAL ACCEPTANCE

### 10.1 Code Quality

**Requirements:**
- [ ] All code compiles without warnings
- [ ] All unit tests passing
- [ ] 90%+ code coverage
- [ ] No hardcoded content values
- [ ] Clear code organization
- [ ] Documentation complete

### 10.2 Architecture

**Requirements:**
- [ ] Combat core has no Godot dependencies
- [ ] All content is JSON-based
- [ ] Schema validation working
- [ ] Systems are composable
- [ ] Clear layer separation
- [ ] No circular dependencies

### 10.3 Performance

**Requirements:**
- [ ] 60 FPS on target hardware
- [ ] < 1ms combat tick
- [ ] < 500MB memory usage
- [ ] No memory leaks
- [ ] Efficient entity pooling
- [ ] Efficient DoT cleanup

### 10.4 Testing

**Requirements:**
- [ ] Unit tests (90%+ coverage)
- [ ] Integration tests
- [ ] Simulation tests
- [ ] Performance tests
- [ ] All tests passing
- [ ] Test results documented

---

## 11. ARCHITECTURE ACCEPTANCE

### 11.1 Layer Separation

**Requirements:**
- [ ] Presentation layer independent of gameplay
- [ ] Gameplay layer independent of Godot
- [ ] Content layer independent of code
- [ ] Validation layer independent of runtime
- [ ] Clear interface boundaries
- [ ] No cross-layer dependencies

### 11.2 Module Dependencies

**Requirements:**
- [ ] Dependency graph documented
- [ ] No circular dependencies
- [ ] Combat core has no external deps
- [ ] All modules use shared Modifier Engine
- [ ] Content validation before runtime

### 11.3 Data-Driven

**Requirements:**
- [ ] All content in JSON
- [ ] Schema validation for all content
- [ ] No hardcoded values in core
- [ ] Content can be modified without code
- [ ] Content version tracking

### 11.4 Extensibility

**Requirements:**
- [ ] New content added via JSON
- [ ] New mechanics added via components
- [ ] Mod-friendly architecture
- [ ] Clear extension points
- [ ] Documentation for extensions

---

## 12. CONTENT ACCEPTANCE

### 12.1 Skills

**Requirements:**
- [ ] 10 active skills in content folder
- [ ] 12 support gems in content folder
- [ ] All skills validate against schema
- [ ] All supports compatible with skills
- [ ] Skills work in gameplay
- [ ] Supports apply correctly

### 12.2 Items

**Requirements:**
- [ ] 30+ items generatable
- [ ] Affix generation working
- [ ] Equipment functional
- [ ] Inventory working
- [ ] Loot generation working
- [ ] Items balance acceptable

### 12.3 Passives

**Requirements:**
- [ ] 40 passive nodes in tree
- [ ] All nodes validate
- [ ] Tree navigation working
- [ ] Passive effects apply
- [ ] Tree progression logical

### 12.4 Monsters

**Requirements:**
- [ ] 5 monster types implemented
- [ ] All monsters balance acceptable
- [ ] Boss has 3 phases
- [ ] Boss mechanics unique
- [ ] Boss defeatable

### 12.5 Maps

**Requirements:**
- [ ] 1 campaign map
- [ ] 1 dungeon map
- [ ] 1 endgame map
- [ ] Map transitions working
- [ ] Map modifiers functional

### 12.6 Content Validation

**Requirements:**
- [ ] All content validates
- [ ] Invalid content rejected
- [ ] Validation errors reported
- [ ] Content version tracked
- [ ] Lore entries present for every area, monster, boss and Unique (`20` §8 N1)

---

## APPENDIX A: ACCEPTANCE CHECKLIST

### A.1 Phase-by-Phase Checklist

| Phase | Technical | Architecture | Content | Testing |
|-------|-----------|--------------|---------|---------|
| Phase 0 | [ ] | [ ] | [ ] | [ ] |
| Phase 1 | [ ] | [ ] | [ ] | [ ] |
| Phase 2 | [ ] | [ ] | [ ] | [ ] |
| Phase 3 | [ ] | [ ] | [ ] | [ ] |
| Phase 4 | [ ] | [ ] | [ ] | [ ] |
| Phase 5 | [ ] | [ ] | [ ] | [ ] |
| Phase 6 | [ ] | [ ] | [ ] | [ ] |
| Vertical Slice | [ ] | [ ] | [ ] | [ ] |

### A.2 Sign-off Requirements

**Each phase requires:**
- [ ] All acceptance criteria met
- [ ] Test results documented
- [ ] Performance metrics met
- [ ] Documentation complete
- [ ] Stakeholder sign-off

---

*Document maintained by development team. Last updated: 2026-01-01*
