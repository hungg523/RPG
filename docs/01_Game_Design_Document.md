# GAME DESIGN DOCUMENT
## Next-Generation ARPG Framework
### Inspired by Grim Dawn × Path of Exile – Independent Implementation

---

## TABLE OF CONTENTS

1. [Executive Summary](#1-executive-summary)
2. [Game Vision & Philosophy](#2-game-vision--philosophy)
3. [Core Gameplay Loop](#3-core-gameplay-loop)
4. [Character System](#4-character-system)
5. [Skill & Combat System](#5-skill--combat-system)
6. [Itemization System](#6-itemization-system)
7. [Progression System](#7-progression-system)
8. [World & Content](#8-world--content)
9. [Endgame Design](#9-endgame-design)
10. [Technical Philosophy](#10-technical-philosophy)
11. [Art & Audio Direction](#11-art--audio-direction)
12. [Acceptance Criteria](#12-acceptance-criteria)

---

## 1. EXECUTIVE SUMMARY

A data-driven, classless Action RPG built on Godot 4 with a pure C# combat simulation layer. The game emphasizes build diversity through a flexible skill gem system, deep itemization with affix-based generation, and combat that rewards tactical decision-making.

**Target Platform:** PC (Windows)
**Game Mode:** Single-player, offline-first (multiplayer-ready architecture)
**Engine:** Godot 4 with C# integration
**Development Style:** Data-driven, simulation-first, mod-friendly

---

## 2. GAME VISION & PHILOSOPHY

### 2.1 Core Philosophy

- **Classless Progression:** Players define their character through choices, not pre-defined classes.
- **Composable Skills:** Active + Support gems create infinite build possibilities.
- **Tactical Combat:** Every action has meaning; positioning, timing, and resource management matter.
- **Data-Driven Content:** All gameplay content is authored in JSON, validated, and separable from code.
- **Simulation-First:** Combat simulator allows balance testing without gameplay integration.

### 2.2 Design Inspirations

| Element | Grim Dawn | Path of Exile | Our Implementation |
|---------|-----------|---------------|-------------------|
| Combat | Real-time action | Real-time action | Real-time ARPG with hit registration |
| Skill System | Skill trees | Gem linking | Active + Support gem composition |
| Itemization | Base types + affixes | Base + affix + unique | Affix system + item-based skills |
| Progression | Attributes + passive | Attributes + passive + specialization | Attributes + passive + specialization |
| Endgame | Maps + modifiers | Maps + modifiers + boss mechanics | Map + modifier + phased boss encounters |

### 2.3 What Makes This Unique

- **Pure C# Combat Core:** Independent of Godot, enabling standalone simulation and modding.
- **Mod SDK:** Designed from the ground up for community content creation.
- **Schema-Validated Content:** JSON Schema validation prevents broken builds at runtime.
- **No Engine Lock:** Combat logic is portable; Godot is just the presentation layer.

---

## 3. CORE GAMEPLAY LOOP

```
┌─────────────────────────────────────────────────────────────────┐
│                         PLAYER LOOP                              │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│   EXPLORE ──> ENGAGE ──> DEFEAT ──> LOOT ──> UPGRADE ──>     │
│       │         │          │          │           │            │
│       │         │          │          │           │            │
│       └─────────┴──────────┴─────────┴───────────┘            │
│                              │                                  │
│                              ▼                                  │
│                    CONTENT PROGRESSION                          │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

### 3.1 Exploration
- Navigate campaign maps and endgame dungeons
- Encounter monsters and elites
- Discover map modifiers and bosses
- Collect loot and resources

### 3.2 Engagement
- Real-time combat with positioning and timing
- Skill execution with resource and cooldown management
- Status effect application and mitigation
- Tactical decision-making (AoE vs single target, crowd control vs damage)

### 3.3 Progression
- Gain experience and level up
- Distribute attributes and passive points
- Equip better gear
- Unlock new skills and supports

---

## 4. CHARACTER SYSTEM

### 4.1 Classless Design

No fixed class restrictions. Players build their character through:

1. **Attribute Distribution** (Strength/Dexterity/Intelligence or custom)
2. **Passive Tree Choices** (40–60 nodes, 40 points available at level 80 per D-P02)
3. **Skill Gem Selection** (10+ active skills, 12+ supports)
4. **Equipment Loadout** (30+ base items with affix-based stats across 4 rarities)

### 4.2 Attributes

| Attribute | Primary Stats | Primary Use Case |
|-----------|---------------|------------------|
| STR | Physical damage, attack speed | Melee DPS builds |
| DEX | Physical evasion, critical chance | Physical evasion/crit builds |
| INT | Spell damage, mana pool | Elemental spell builds |

### 4.3 Stats System

**Base Stats:**
- Life, Mana, Energy Shield
- Physical Resistance (Fire, Cold, Lightning, Acid, Chaos)
- Evasion, Evasion Efficacy
- Block Chance, Block Effectiveness

**Derived Stats:**
- EHP (Effective Health Pool)
- DPS (Damage Per Second)
- DoT DPS (Damage over Time Per Second)
- Crit Multiplier
- Attack/Spell Speed

### 4.4 Level & Experience

- **Max Level:** 80 (Vertical Slice)
- **Experience Curve:** Exponential (`100 × L^1.8`, `D-P07`)
- **Level Rewards:** `+4 Life`, `+2 Mana`, `+3 Attribute points` per level; `+1 Passive point` on odd levels (`ceil(Level/2)`, 40 total at L80 per `D-P02`, `D-P06`; skills are acquired via gem drops, no skill points per `D-P03`)

---

## 5. SKILL & COMBAT SYSTEM

### 5.1 Skill Gem System

> **In-world origin:** skill and support gems are **fallglass** — shards and lenses of
> ash-glass that trapped the planes' bleed when the Veil broke; attribute requirements
> and Mana costs are the fiction of invoking them (`21_Narrative_Bible.md` §2.5).

```
┌─────────────────────────────────────────────────────────────────┐
│                        SKILL COMPOSITION                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│   ACTIVE GEM ─────────────────────────────────────────────────  │
│   │                                                           │  │
│   │  [Fireball] ─────────────────────────────────────────────  │  │
│   │  │  - Base: 50-100 Fire Damage                           │  │
│   │  │  - Cooldown: 2s                                       │  │
│   │  │  - Resource: 10 Mana                                  │  │
│   │  │  - Tags: [Fire] [Projectile] [Single Target]          │  │
│   │  │  - Requirements: 10 INT                               │  │
│   │  │  - Effects: Adds 10-20 Fire Damage per 25 DEX        │  │
│   │  └───────────────────────────────────────────────────────┘  │
│   │                                                              │
│   SUPPORT GEMS                                                  │
│   │  [Increased Fire Damage] → +50% Fire Damage                │
│   │  [Fire Penetration] → +20% Fire Penetration                │
│   │  [Spell Damage] → +15% to Spell Damage                     │
│   │  [Increased Cooldown Recovery] → +20% Cooldown Recovery    │
│   └─────────────────────────────────────────────────────────────┘
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

### 5.2 Active Skills (Vertical Slice: 10 Skills)

| ID | Name | Type | Tags | Damage Type |
|----|------|------|------|-------------|
| SKL001 | Fireball | Projectile | [Fire] [Spell] [Projectile] [Single Target] | Fire |
| SKL002 | Ice Nova | AoE | [Cold] [Spell] [Area] | Cold |
| SKL003 | Lightning Bolt | Projectile | [Lightning] [Spell] [Projectile] [Single Target] | Lightning |
| SKL004 | Poison Cloud | DoT | [Poison] [Spell] [Area] [DoT] | Chaos |
| SKL005 | Emberfall | AoE | [Fire] [Spell] [Area] [DoT] | Fire |
| SKL006 | Arcane Lash | Attack / Strike | [Lightning] [Attack] [Spell] [Single Target] | Lightning |
| SKL007 | Cold Snap | Single Target | [Cold] [Spell] [Single Target] [Stun] | Cold |
| SKL008 | Acid Spray | Attack / Cone | [Acid] [Attack] [Area] [DoT] | Acid |
| SKL009 | Chaos Wave | AoE | [Chaos] [Spell] [Area] | Chaos |
| SKL010 | Energy Vortex | Summon | [Chaos] [Spell] [Summon] | Chaos |

### 5.3 Support Gems (Vertical Slice: 12 Supports)

| ID | Name | Required Tags | Effect |
|----|------|---------------|--------|
| SUP001 | Increased Damage | All | +20% to Damage |
| SUP002 | Fire Damage | [Fire] | +50% to Fire Damage |
| SUP003 | Cold Damage | [Cold] | +50% to Cold Damage |
| SUP004 | Lightning Damage | [Lightning] | +50% to Lightning Damage |
| SUP005 | Acid Damage | [Acid] | +50% to Acid Damage |
| SUP006 | Chaos Damage | [Chaos] | +50% to Chaos Damage |
| SUP007 | Critical Multiplier | All | +25% to Critical Multiplier |
| SUP008 | Critical Chance | All | +5% to Critical Chance |
| SUP009 | Cooldown Reduction | All | -10% to Cooldown |
| SUP010 | Reduced Resource Cost | All | -10% to Resource Cost |
| SUP011 | Increased Area of Effect | [Area] | +30% to Area of Effect |
| SUP012 | Reduced Enemy Resistance | All | -10% to Enemy Resistance |

### 5.4 Damage Types

| Type | Symbol | Description |
|------|--------|-------------|
| Physical | ⚔️ | Standard physical damage |
| Fire | 🔥 | Fire element damage |
| Cold | ❄️ | Cold/ice element damage |
| Lightning | ⚡ | Lightning element damage |
| Acid | ☠️ | Acid/corrosion damage |
| Chaos | ☢️ | Unstable chaotic damage |

### 5.5 Combat Mechanics

#### Hit System
- **Hit Chance:** Skill hit vs. enemy evasion
- **Damage:** Calculated after hit confirmation
- **Effects:** Triggers on hit (procs, triggers)

#### Critical Hits
- **Critical Chance:** Stat-based probability
- **Critical Multiplier:** 2.0x base (configurable)
- **Trigger:** OnCritical triggers activated on critical hits

#### Damage Over Time (DoT)
- **Types:** Poison, Bleed, Burn
- **Stack Policies:**
  - **Independent:** Each stack is separate
  - **Additive:** Stacks add to total
  - **Highest:** Only the highest damage applies
  - **Limited:** Maximum stack count
- **Refresh:** DoT refreshes on damage tick or trigger

#### Status Effects

| Effect | Type | Duration | Stack Policy |
|--------|------|----------|--------------|
| Poison | DoT | 5s | Independent |
| Bleed | DoT | 8s | Independent |
| Burn | DoT | 6s | Independent |
| Ignite | DoT | 5s | Highest only |
| Frozen | Stun | 3s | Single |
| Stunned | Stun | 2s | Single |
| Slowed | Speed Reduction | 5s | Single |

> **[X25 fixed]:** "Frozen" appeared twice (3 s stun *and* 5 s slow). One row now;
> the 5 s slow is `Slowed`. Full table: `11` §6.3.

#### Resistance System

```
Final Damage = Base × Π(1 + Moreᵢ) × Π(1 − Lessⱼ) × (1 + ΣIncreased − ΣReduced) × Conversion
Resistance = 0% (Neutral), clamped Player [-50%, +50%], Enemy [-50%, +75%] (D-C07)
Final Damage Taken = Final Damage × (100% / (100% + EffectiveResistance%))
```

| Resistance | Damage Taken |
|------------|--------------|
| -50% (Vulnerable) | 150% |
| -25% | 133% |
| 0% (Neutral) | 100% |
| +25% | 80% |
| +50% | 67% |

### 5.6 Trigger System

Triggers are events that activate effects:

| Trigger | Description |
|---------|-------------|
| OnHit | Activated on successful hit |
| OnCritical | Activated on critical hit |
| OnKill | Activated on enemy death |
| OnDamageTaken | Activated when enemy takes damage |
| OnStart | Activated when effect starts |
| OnEnd | Activated when effect ends |

**Anti-Trigger Loop:**
- Maximum recursion depth: 10
- Event budget per tick: 1000 events
- Self-trigger prevention for short-duration effects

---

## 6. ITEMIZATION SYSTEM

### 6.1 Item Types

| Type | Description | Examples |
|------|-------------|----------|
| Base Items | Generic item containers | Wands, Staves, Swords, Helmets, Chests, Boots |
| Normal Items | Base items with affixes | Common, Magic, Rare items |
| Unique Items | Named items with unique effects | Unique weapons, armor |
| Fossils | Unique item components | Unique weapon/armor bases |

### 6.2 Affix System

```
Item Name = [Prefix] + [Base Type] + [Suffix]

Example: "Fire" + "Staff" + "of Destruction"
```

**Prefixes:**
- Damage type (Fire, Cold, Lightning, etc.)
- Stat bonuses (Strength, Intelligence, etc.)
- Skill bonuses (Fireball damage, etc.)

**Suffixes:**
- Damage type (of Fire, of Cold, etc.)
- Stat bonuses (of Life, of Mana, etc.)
- Special effects (of Destruction, of Accuracy, etc.)

### 6.3 Rarity System

| Rarity | Color | Affix Rules |
|--------|-------|-------------|
| Common | White | 2 prefixes, 1 suffix (Tier 4 only) |
| Magic | Blue | 3 prefixes, 1 suffix (Tier 3–4) |
| Rare | Yellow | 2 prefixes, 2 suffixes (Tier 1–2) |
| Unique | Orange | Fixed unique name, bespoke unique affixes |

### 6.4 Item Properties

Each item has:

- **Base Type:** Determines item category and stats
- **Rarity:** Common, Magic, Rare, Unique
- **Requirements:** Level, attributes to equip
- **Implicit Modifiers:** Built-in from base type
- **Explicit Modifiers:** From affixes (prefix/suffix)
- **Unique Effects:** If unique, replaces all affixes

### 6.5 Equipment Slots

| Slot | Type | Equipable By |
|------|------|--------------|
| Main Hand | Weapon | All (two-handed occupies Off Hand too) |
| Off Hand | Weapon / Shield | All |
| Helm | Armor | All |
| Chest | Armor | All |
| Gloves | Armor | All |
| Boots | Armor | All |
| Amulet | Jewelry | All |
| Ring (Left) | Jewelry | All |
| Ring (Right) | Jewelry | All |
| Quiver | Special | All (no class restrictions — D-I03) |

> **[X26 fixed]:** "Two-handed classes" / "Rangers" removed — the game is classless
> (`D-I03`); gating is level + attributes only. Authoritative table: `14` §5.1.

---

## 7. PROGRESSION SYSTEM

### 7.1 Passive Skill Tree

**Structure:**
- **Total Nodes:** 40 (Vertical Slice)
- **Points Available:** 40 at max level — `ceil(Level / 2)` (D-P02, `12` §4.1)
- **Node Types:**
  - **Standard:** Single effect
  - **Linked:** Requires another node
  - **Alternative:** Choose one of two
  - **Keystone:** Changes game mechanics

**Tree Layout:**
```
                    [Level 1]
                  /           \
               [L2]           [L2]
              /    \         /      \
           [L3] [L3]   [L3]     [L3]
          ...       ...     ...      ...
         (Branching continues)
```

### 7.2 Specialization

**Specialization Points:**
- Earned: 1 per level after level 10
- Total Available: **70** at level 80 (D-P04, `12` §5)
- Used to unlock advanced skill variants (content deferred — accrual only in slice)

**Specialization Skills:**
- Advanced versions of base skills
- Unique mechanics and effects

### 7.3 Skill Points

> **[X27 fixed] Skill points do not exist (D-P03).** Skills are acquired through gem
> drops (`12` §2). This section previously granted 80 points with no defined use —
> deleted; see `12_Progression_Specification.md`.

---

## 8. WORLD & CONTENT

### 8.1 Campaign Progression

**Act 1: The Beginning**
- Tutorial area
- Introduction to combat
- Basic loot and progression

**Act 2: The Challenge**
- Increased difficulty
- New mechanics introduced
- Better loot tables

**Act 3: The Endgame**
- Boss encounters
- Map modifiers
- Endgame content unlock

### 8.2 Map System

**Map Types:**
- **Campaign Maps:** Linear progression
- **Dungeons:** Repeatable with modifiers
- **Endgame Maps:** High-tier content

**Map Features:**
- Monster spawns (procedural placement)
- Boss encounters
- Map modifiers (stackable)
- Loot tables
- Exits to next area

### 8.3 Monster Types

| Type | Description | Examples |
|------|-------------|----------|
| Normal | Basic enemies | Hollow Thrall, Cinder Acolyte, Plague Hound |
| Elite | Enhanced stats & monster mods | Bone Guard, Storm Siren, Rare/Elite Packs |
| Boss | Major encounters | The Warlord (`B01`), The Answering Flame (`B02`), The Ossuary King (`B03`) |

### 8.4 Boss Design

**Boss Encounters:**
- **Health:** authored at **5000** (D-N04 — supersedes "10× normal elite" ≈ 4000) **[X28 fixed]**
- **Phases:** 3 phases (33% health each)
- **Mechanics:** Unique abilities per phase
- **Loot:** Unique drops, high-value gear

**Example Boss: The Warlord**
- **Phase 1:** Basic melee attacks
- **Phase 2:** Adds AoE attacks at 66% health
- **Phase 3:** Ultimate ability, increased damage at 33% health

---

## 9. ENDGAME DESIGN

### 9.1 Endgame Progression

| Tier | Description | Unlock At |
|------|-------------|----------|
| Tier 1 | Normal maps | Act 3 |
| Tier 2 | Increased difficulty | Act 3 |
| Tier 3 | Map modifiers | Act 3 |
| Tier 4 | Boss encounters | Act 3 |

### 9.2 Map Modifiers

**Categories:**
- **Damage:** Increased damage, increased resistance
- **Monster:** Increased health, increased damage, new behaviors
- **Player:** Increased life, increased mana, increased stats
- **Loot:** Better drops, unique drops

**Stacking:**
- Maximum 5 modifiers per map
- Modifiers can be additive or multiplicative

### 9.3 Endgame Content

- **Maps:** 10+ unique maps
- **Bosses:** 5+ unique bosses
- **Loot:** Unique items, high-tier gear
- **Achievements:** Endgame-specific challenges

---

## 10. TECHNICAL PHILOSOPHY

### 10.1 Data-Driven Design

**Content Separation:**
- All gameplay content in JSON files
- JSON Schema validation
- Separate content from code

**Example Structure:**
```
Content/
├── Skills/
│   ├── SKL001_Fireball.json
│   ├── SKL002_IceNova.json
│   └── ...
├── Supports/
│   ├── SUP001_IncreasedDamage.json
│   └── ...
├── Passives/
│   ├── PNS001_Strength.json
│   └── ...
├── Items/
│   ├── ITM001_Wand.json
│   └── ...
└── Monsters/
    ├── MON001_HollowThrall.json
    └── ...
```

### 10.2 Simulation-First

**Combat Simulator:**
- Pure C# implementation
- No Godot dependency
- Standalone executable
- DPS/DoT/trigger testing

**Balance Testing:**
- Test damage formulas without gameplay
- Verify DoT calculations
- Validate trigger resolution

### 10.3 Mod-Friendly

**Mod SDK:**
- Load external JSON content
- Custom mod folders
- Hot-reload support
- No code changes required for content mods

### 10.4 Performance

**Optimization Goals:**
- 60 FPS on mid-range hardware
- Efficient DoT cleanup
- Smart entity pooling
- Minimal GC pressure

---

## 11. ART & AUDIO DIRECTION

### 11.1 Visual Style & World Scale **[D-T10]**

- **2D Isometric Engine Space:** `Node2D` / `NavigationRegion2D` world space (`1.0 meter = 64 px`), base player movement `4.0 m/s` (`256 px/s`), 6 collision layers (`22` §1.2)
- **Stylized Low-Poly 2.5D:** Pre-rendered low-poly 2.5D sprites and painted isometric tilesets across 8 scene layers (`L0–L7`, `22` §1.1)
- **Clean UI:** Minimalist, readable combat telegraphs and crisp contrast silhouettes (`22` §5)
- **Particle Effects:** Combat feedback

### 11.2 Audio Direction

- **Dynamic Music:** Adapts to combat intensity
- **Distinct Skill Sounds:** Each skill has unique audio
- **Environmental Audio:** Map-specific ambience
- **Voice Lines:** Key events and boss interactions

---

## 12. ACCEPTANCE CRITERIA

> **[X30] Informational summary only — `10_Acceptance_Criteria.md` is authoritative**
> (rule 1.3 in `00`). Where any line here differs from `10`, `10` wins.

### 12.1 Phase 0 - Research & Foundation

- [ ] Complete GDD and TDD
- [ ] Godot C# prototype validated
- [ ] Solution structure established
- [ ] JSON Schema validation working
- [ ] Test framework configured

### 12.2 Phase 1 - Combat Core

- [ ] Attribute/Stat system functional
- [ ] Damage calculation accurate
- [ ] Resistance system working
- [ ] Hit/Critical/DoT implemented
- [ ] Trigger system functional
- [ ] Combat simulator running
- [ ] Unit tests passing (90%+ coverage)

### 12.3 Phase 2 - Skill Gem Engine

- [ ] Active skill system working
- [ ] Support gem system working
- [ ] Compatibility rules enforced
- [ ] Skill composition functional
- [ ] Resource/cooldown management working

### 12.4 Phase 3 - Character Progression

- [ ] Passive tree system working
- [ ] Attribute allocation functional
- [ ] Specialization system working
- [ ] Level/experience system complete

### 12.5 Phase 4 - Itemization

- [ ] Base item system working
- [ ] Affix generation functional
- [ ] Equipment system complete
- [ ] Inventory management working
- [ ] Loot generation functional

### 12.6 Phase 5 - Playable Game

- [ ] Isometric camera functional
- [ ] Character controller working
- [ ] Animation system integrated
- [ ] Enemy AI functional
- [ ] Combat integration complete
- [ ] Boss encounter working

### 12.7 Phase 6 - Endgame

- [ ] Map system working
- [ ] Map modifiers functional
- [ ] Boss progression complete
- [ ] Save/load system working
- [ ] Endgame rewards functional

### 12.8 Vertical Slice Deliverables

- [ ] 1 playable character
- [ ] 2 build archetypes (Poison Assassin, Elemental Arcanist)
- [ ] 10 Active Skills
- [ ] 12 Support Gems
- [ ] 40 Passive Nodes
- [ ] 30 Equipment Items
- [ ] 5 Monster Types
- [ ] 1 Boss with 3 phases
- [ ] 1 Campaign Area
- [ ] 1 Dungeon
- [ ] 1 Endgame Map
- [ ] Full Inventory/Equipment/Loot
- [ ] Progression system complete
- [ ] Save/Load complete

---

## APPENDIX A: GLOSSARY

| Term | Definition |
|------|------------|
| Affix | Item modifier (prefix/suffix) |
| AoE | Area of Effect |
| DoT | Damage over Time |
| EHP | Effective Health Pool |
| Gem | Skill container (Active/Support) |
| Keystone | Passive tree node that changes mechanics |
| Mod | Modifier (stat or effect) |
| Proc | Triggered effect |
| Resist | Damage resistance |
| Snapshot | Saved values at effect start |

---

## APPENDIX B: VERSION HISTORY

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-01-01 | Initial GDD |

---

*Document maintained by development team. Last updated: 2026-01-01*
