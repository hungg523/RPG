# VERTICAL SLICE IMPLEMENTATION PLAN
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Overview](#1-overview)
2. [Vertical Slice Definition](#2-vertical-slice-definition)
3. [Phase 0: Foundation](#3-phase-0-foundation)
4. [Phase 1: Combat Core](#4-phase-1-combat-core)
5. [Phase 2: Skill Engine](#5-phase-2-skill-engine)
6. [Phase 3: Progression](#6-phase-3-progression)
7. [Phase 4: Itemization](#7-phase-4-itemization)
8. [Phase 5: Playable Integration](#8-phase-5-playable-integration)
9. [Phase 6: Endgame](#9-phase-6-endgame)
10. [Testing Strategy](#10-testing-strategy)
11. [Timeline](#11-timeline)
12. [Milestone Deliverables](#12-milestone-deliverables)

---

## 1. OVERVIEW

This document defines the implementation plan for the first vertical slice of the ARPG framework. The vertical slice demonstrates a complete, playable game loop from start to finish.

> **[X30] All "Acceptance Criteria" sections in this document are informational
> summaries — `10_Acceptance_Criteria.md` is authoritative** (rule 1.3 in `00`).
> Where any line here differs from `10`, `10` wins.

**Goal:** Create a playable prototype with 2 distinct build archetypes, 10 skills, 12 supports, and complete combat progression.

---

## 2. VERTICAL SLICE DEFINITION

### 2.1 Scope

**What's IN:**
- 1 playable character with full stats
- 2 build archetypes (Poison Assassin, Elemental Arcanist)
- 10 active skills
- 12 support gems
- 40 passive nodes
- 30 equipment items
- 5 monster types
- 1 boss with 3 phases
- Complete combat system
- Save/load system

**What's OUT:**
- Multiplayer
- Complex map navigation
- Voice acting
- Advanced animations
- Extensive quest system

### 2.2 Build Archetypes

#### Build 1: Poison Assassin
- **Focus:** Chaos damage, DoT, critical hits
- **Key Skills:** Poison Cloud, Chaos Wave, Arcane Lash
- **Key Supports:** Chaos Damage, Critical Chance, Cooldown Reduction
- **Playstyle:** High burst, sustained DoT damage

#### Build 2: Elemental Arcanist
- **Focus:** Elemental damage, AoE, crowd control
- **Key Skills:** Fireball, Ice Nova, Emberfall
- **Key Supports:** Elemental Damage, Increased AoE, Reduced Resistance
- **Playstyle:** AoE damage, crowd control, burst

---

## 3. PHASE 0: FOUNDATION

### 3.1 Objectives

- Set up project structure
- Define data schemas
- Create base interfaces
- Implement stat system
- Implement modifier engine
- Create combat simulator
- Write unit tests

### 3.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 0.1 | Create project structure | Solution, folders | Project builds |
| 0.2 | Define JSON schemas | Schema/*.json | Content validates |
| 0.3 | Create base interfaces | Core/*.cs | Interfaces compile |
| 0.4 | Implement stat system | Core/Stats/*.cs | Stats calculate correctly |
| 0.5 | Implement modifier engine | Core/Modifier/*.cs | Modifiers apply correctly |
| 0.6 | Implement combat calculator | Core/Combat/*.cs | Damage calculates correctly |
| 0.7 | Implement event system | Core/Event/*.cs | Events fire correctly |
| 0.8 | Implement DoT manager | Core/Status/*.cs | DoTs tick correctly |
| 0.9 | Create combat simulator | Simulator/*.cs | Simulator runs |
| 0.10 | Write unit tests | Tests/*.cs | 90%+ coverage |

### 3.3 Acceptance Criteria

- [ ] All unit tests passing
- [ ] Combat simulator functional
- [ ] Damage calculations match specification
- [ ] No hardcoded content values
- [ ] Content validates against schema

### 3.4 Deliverables

- `CombatSimulator.exe`
- `ContentValidator.exe`
- Unit test report
- Schema files

---

## 4. PHASE 1: COMBAT CORE

### 4.1 Objectives

- Implement full combat system
- Add hit/critical mechanics
- Implement resistance system
- Add status effects
- Create combat events

### 4.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 1.1 | Implement ICombatant | Combat/ICombatant.cs | Interface compiles |
| 1.2 | Implement HitResult | Combat/HitResult.cs | Struct compiles |
| 1.3 | Add hit confirmation | Combat/HitConfirmation.cs | Hit checks work |
| 1.4 | Add critical system | Combat/Critical.cs | Criticals work |
| 1.5 | Implement resistance | Combat/Resistance.cs | Resistance correct |
| 1.6 | Add penetration | Combat/Penetration.cs | Penetration works |
| 1.7 | Create status effects | Status/StatusEffect.cs | Effects apply |
| 1.8 | Implement DoT system | Status/DoTManager.cs | DoTs tick |
| 1.9 | Add combat events | Event/CombatEvents.cs | Events fire |
| 1.10 | Update combat simulator | Simulator/CombatSim.cs | Simulator shows combat |

### 4.3 Acceptance Criteria

- [ ] Hit system functional
- [ ] Critical hits working
- [ ] Resistance calculations correct
- [ ] DoT system working
- [ ] Events fire in correct order
- [ ] No trigger loops

### 4.4 Deliverables

- Combat core module
- Status effect module
- Updated combat simulator

---

## 5. PHASE 2: SKILL ENGINE

### 5.1 Objectives

- Implement skill loading
- Add support gem system
- Create skill execution
- Implement targeting
- Add resource/cooldown management

### 5.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 2.1 | Create skill data loader | Skills/Loader.cs | Loads from JSON |
| 2.2 | Implement ISkillExecutor | Skills/Executor.cs | Executes skills |
| 2.3 | Add support compatibility | Skills/Compatibility.cs | Checks tags |
| 2.4 | Implement skill composition | Skills/Composition.cs | Combines supports |
| 2.5 | Create targeting system | Skills/Targeting.cs | Finds targets |
| 2.6 | Add resource management | Skills/Resource.cs | Checks resources |
| 2.7 | Implement cooldowns | Skills/Cooldown.cs | Cooldowns work |
| 2.8 | Add trigger procs | Skills/Triggers.cs | Procs fire |
| 2.9 | Create skill effects | Skills/Effects.cs | Effects apply |
| 2.10 | Update combat simulator | Simulator/SkillSim.cs | Shows skill execution |

### 5.3 Acceptance Criteria

- [ ] Skills load from JSON
- [ ] Support gems apply correctly
- [ ] Skill composition working
- [ ] Resource checks functional
- [ ] Cooldowns working
- [ ] Triggers fire

### 5.4 Deliverables

- Skill engine module
- Support gem system
- Updated combat simulator

---

## 6. PHASE 3: PROGRESSION

### 6.1 Objectives

- Implement attribute system
- Create passive tree
- Add specialization
- Implement level/experience

### 6.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 3.1 | Create Attributes class | Progression/Attributes.cs | Stats calculate |
| 3.2 | Implement ICharacter | Progression/ICharacter.cs | Character compiles |
| 3.3 | Create PassiveNode data | Progression/PassiveNode.cs | Node loads |
| 3.4 | Implement PassiveTree | Progression/PassiveTree.cs | Tree works |
| 3.5 | Add level system | Progression/Level.cs | Leveling works |
| 3.6 | Implement specialization | Progression/Specialization.cs | Specializations work |
| 3.7 | Create character save/load | Progression/SaveLoad.cs | Saves/loads correctly |

### 6.3 Acceptance Criteria

- [ ] Attributes apply correctly
- [ ] Passive tree functional
- [ ] Leveling system working
- [ ] Specialization working
- [ ] Save/load functional

### 6.4 Deliverables

- Progression module
- Character save/load

---

## 7. PHASE 4: ITEMIZATION

### 7.1 Objectives

- Implement item system
- Add affix generation
- Create equipment
- Implement inventory

### 7.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 4.1 | Create IItem interface | Items/IItem.cs | Interface compiles |
| 4.2 | Implement item data | Items/ItemData.cs | Item loads |
| 4.3 | Add affix generator | Items/AffixGenerator.cs | Generates affixes |
| 4.4 | Create item stats | Items/ItemStats.cs | Stats apply |
| 4.5 | Implement equipment | Items/Equipment.cs | Equips items |
| 4.6 | Create inventory system | Items/Inventory.cs | Inventory works |
| 4.7 | Add loot generation | Items/LootGenerator.cs | Generates loot |

### 7.3 Acceptance Criteria

- [ ] Items load from JSON
- [ ] Affix generation working
- [ ] Equipment functional
- [ ] Inventory working
- [ ] Loot generation working

### 7.4 Deliverables

- Item system module
- Equipment system
- Loot generator

---

## 8. PHASE 5: PLAYABLE INTEGRATION

### 8.1 Objectives

- Integrate combat with skills
- Create enemy AI
- Implement boss encounters
- Add map system

### 8.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 5.1 | Create player controller | Gameplay/PlayerController.cs | Player moves |
| 5.2 | Implement enemy AI | AI/EnemyAI.cs | Enemies attack |
| 5.3 | Create boss AI | AI/BossAI.cs | Boss has phases |
| 5.4 | Add map system | World/MapSystem.cs | Map renders |
| 5.5 | Implement combat integration | Combat/CombatIntegration.cs | Combat works |
| 5.6 | Add skill execution in game | Gameplay/SkillExecution.cs | Skills cast |
| 5.7 | Create enemy spawning | World/Spawner.cs | Enemies spawn |

### 8.3 Acceptance Criteria

- [ ] Player can move
- [ ] Player can cast skills
- [ ] Enemies attack player
- [ ] Boss has 3 phases
- [ ] Combat is playable

### 8.4 Deliverables

- Playable game loop
- Boss encounter
- Combat integration

---

## 9. PHASE 6: ENDGAME

### 9.1 Objectives

- Implement endgame maps
- Add map modifiers
- Create endgame loot
- Complete save/load

### 9.2 Tasks

| Task | Description | Files | Acceptance |
|------|-------------|-------|------------|
| 6.1 | Create endgame map | World/EndgameMap.cs | Map renders |
| 6.2 | Implement map modifiers | World/MapModifiers.cs | Modifiers apply |
| 6.3 | Add endgame loot table | Items/EndgameLoot.cs | Better loot drops |
| 6.4 | Complete save/load system | SaveLoad/SaveLoad.cs | Full save/load |
| 6.5 | Add achievement system | Progression/Achievements.cs | Achievements track |

### 9.3 Acceptance Criteria

- [ ] Endgame map playable
- [ ] Map modifiers working
- [ ] Endgame loot functional
- [ ] Save/load complete
- [ ] Achievements tracking

### 9.4 Deliverables

- Endgame content
- Complete save/load
- Achievement system

---

## 10. TESTING STRATEGY

### 10.1 Unit Tests

**Coverage Requirements:**
- Combat calculations: 100%
- Modifier application: 100%
- Skill execution: 90%
- Item generation: 90%

### 10.2 Integration Tests

**Test Cases:**
- Skill + Support combination
- Item stat application
- DoT stacking
- Trigger resolution

### 10.3 Simulation Tests

**Combat Simulator Tests:**
- DPS calculations
- DoT calculations
- Boss kill time
- Trigger loop prevention

### 10.4 Performance Tests

**Stress Tests:**
- 100+ entities
- 50+ DoTs
- 1000+ events per tick
- Memory usage under load

---

## 11. TIMELINE

### 11.1 Phase Timeline

| Phase | Duration | Milestone |
|-------|----------|-----------|
| Phase 0 | 2 weeks | Foundation complete |
| Phase 1 | 3 weeks | Combat core complete |
| Phase 2 | 3 weeks | Skill engine complete |
| Phase 3 | 2 weeks | Progression complete |
| Phase 4 | 2 weeks | Itemization complete |
| Phase 5 | 3 weeks | Playable integration |
| Phase 6 | 2 weeks | Endgame complete |

**Total: ~17 weeks (4 months)**

### 11.2 Milestone Dates

| Milestone | Date | Deliverable |
|-----------|------|-------------|
| M1 | Week 2 | Combat Simulator |
| M2 | Week 5 | Combat Core |
| M3 | Week 8 | Skill Engine |
| M4 | Week 10 | Progression System |
| M5 | Week 12 | Itemization |
| M6 | Week 15 | Playable Game |
| M7 | Week 17 | Complete Vertical Slice |

---

## 12. MILESTONE DELIVERABLES

### 12.1 Milestone 1: Foundation (Week 2)

**Deliverables:**
- Project structure
- JSON schemas
- Base interfaces
- Stat system
- Modifier engine
- Combat simulator

**Acceptance:**
- All unit tests passing
- Simulator functional
- No hardcoded content

### 12.2 Milestone 2: Combat Core (Week 5)

**Deliverables:**
- Full combat system
- Hit/critical mechanics
- Resistance system
- Status effects
- DoT system
- Combat events

**Acceptance:**
- All combat features working
- No trigger loops
- Events fire in order

### 12.3 Milestone 3: Skill Engine (Week 8)

**Deliverables:**
- Skill loading
- Support gems
- Skill execution
- Targeting
- Resource/cooldown
- Trigger procs

**Acceptance:**
- Skills load from JSON
- Supports apply correctly
- Resources/cooldowns work

### 12.4 Milestone 4: Progression (Week 10)

**Deliverables:**
- Attributes
- Passive tree
- Specialization
- Leveling
- Save/load

**Acceptance:**
- Character progression working
- Save/load functional
- All 40 passives in tree

### 12.5 Milestone 5: Itemization (Week 12)

**Deliverables:**
- Item system
- Affix generation
- Equipment
- Inventory
- Loot

**Acceptance:**
- Items generate correctly
- Equipment functional
- Inventory working

### 12.6 Milestone 6: Playable Game (Week 15)

**Deliverables:**
- Player controller
- Enemy AI
- Boss encounter
- Map system
- Combat integration

**Acceptance:**
- Game is playable
- Boss has 3 phases
- Combat works

### 12.7 Milestone 7: Complete (Week 17)

**Deliverables:**
- Endgame map
- Map modifiers
- Endgame loot
- Complete save/load
- Achievement system

**Acceptance:**
- All vertical slice requirements met
- 2 build archetypes playable
- Full game loop complete

---

## APPENDIX A: CONTENT REQUIREMENTS

### A.1 Skills (10 Active)

| ID | Name | Type / Category | Damage |
|----|------|-----------------|--------|
| SKL001 | Fireball | Projectile (`Spell`) | Fire |
| SKL002 | Ice Nova | AoE (`Spell`) | Cold |
| SKL003 | Lightning Bolt | Projectile (`Spell`) | Lightning |
| SKL004 | Poison Cloud | DoT (`Spell`) | Chaos |
| SKL005 | Emberfall | AoE (`Spell`) | Fire |
| SKL006 | Arcane Lash | Single Target (`Attack`, `Spell`, weapon-scaled per D-C22) | Lightning |
| SKL007 | Cold Snap | Single Target (`Spell`) | Cold |
| SKL008 | Acid Spray | DoT / Cone (`Attack`, weapon-scaled per D-C22) | Acid |
| SKL009 | Chaos Wave | AoE (`Spell`) | Chaos |
| SKL010 | Energy Vortex | Summon (`Spell`) | Chaos |

### A.2 Supports (12)

| ID | Name | Effect |
|----|------|--------|
| SUP001 | Increased Damage | +20% |
| SUP002 | Fire Damage | +50% Fire |
| SUP003 | Cold Damage | +50% Cold |
| SUP004 | Lightning Damage | +50% Lightning |
| SUP005 | Acid Damage | +50% Acid |
| SUP006 | Chaos Damage | +50% Chaos |
| SUP007 | Critical Multiplier | +25% |
| SUP008 | Critical Chance | +5% |
| SUP009 | Cooldown Reduction | -10% |
| SUP010 | Reduced Resource Cost | -10% |
| SUP011 | Increased AoE | +30% |
| SUP012 | Reduced Enemy Resistance | -10% |

### A.3 Passive Nodes (40)

- 10 Attribute nodes (STR/DEX/INT)
- 10 Combat nodes (Damage/Crit/Speed)
- 10 DoT nodes (Poison/Bleed/Burn)
- 10 Utility nodes (Heal/Resist/Block)

### A.4 Items (30 Base Definitions, `D-I04`)

- **30 base item definitions** = 6 weapon bases (`Wand`, `Staff`, `Sword`, `Dagger`, `Bow`, `Shield`) + 24 armor/jewelry bases (`12` armor + `12` jewelry/quiver), each rollable across **4 rarities** (`Common`, `Magic`, `Rare`, `Unique`)

### A.5 Monsters (5 Canonical Types + Boss, `15` §6 / `21` §8)

| ID | Type | Name | Base HP | Base Damage |
|----|------|------|---------|-------------|
| MON001 | Normal | Hollow Thrall | 60 | 8 |
| MON002 | Normal | Cinder Acolyte | 45 | 12 |
| MON003 | Normal | Plague Hound | 80 | 10 |
| MON004 | Elite | Bone Guard | 260 | 18 |
| MON005 | Elite | Storm Siren | 180 | 22 |
| MON006 | Boss (B01) | The Warlord | 5000 | 100 |

### A.6 Boss Phases

| Phase | Health % | Mechanic |
|-------|---------|----------|
| Phase 1 | 100-67% | Basic attacks |
| Phase 2 | 66-33% | Adds AoE attacks |
| Phase 3 | 33-0% | Ultimate ability, increased damage |

---

*Document maintained by development team. Last updated: 2026-01-01*
