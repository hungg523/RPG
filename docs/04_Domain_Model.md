# DOMAIN MODEL AND DEPENDENCY GRAPH
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Domain Model Overview](#1-domain-model-overview)
2. [Core Domain Entities](#2-core-domain-entities)
3. [Value Objects](#3-value-objects)
4. [Aggregates](#4-aggregates)
5. [Domain Events](#5-domain-events)
6. [Dependency Graph](#6-dependency-graph)
7. [Interface Assignments](#7-interface-assignments)

---

## 1. DOMAIN MODEL OVERVIEW

This document defines the domain model for the ARPG framework, including core entities, value objects, aggregates, and their relationships.

### 1.1 Domain Boundaries

```
┌─────────────────────────────────────────────────────────────────┐
│                         DOMAIN LAYERS                            │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  COMBAT DOMAIN                                           │  │
│  │  ┌────────────────────────────────────────────────────┐  │  │
│  │  │  Entities: Combatant, Boss, Monster                │  │  │
│  │  │  Value Objects: Damage, Health, Resistance        │  │  │
│  │  │  Events: OnHit, OnCritical, OnKill                │  │  │
│  │  └────────────────────────────────────────────────────┘  │  │
│  └──────────────────────────────────────────────────────────┘  │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  SKILL DOMAIN                                             │  │
│  │  ┌────────────────────────────────────────────────────┐  │  │
│  │  │  Entities: Skill, Support, PassiveNode             │  │  │
│  │  │  Value Objects: SkillData, SupportData            │  │  │
│  │  │  Events: SkillExecuted, SkillCompleted            │  │  │
│  │  └────────────────────────────────────────────────────┘  │  │
│  └──────────────────────────────────────────────────────────┘  │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  ITEM DOMAIN                                              │  │
│  │  ┌────────────────────────────────────────────────────┐  │  │
│  │  │  Entities: Item, Equipment, Inventory              │  │  │
│  │  │  Value Objects: Rarity, ItemSlot, Affix           │  │  │
│  │  │  Events: ItemEquipped, ItemUnequipped             │  │  │
│  │  └────────────────────────────────────────────────────┘  │  │
│  └──────────────────────────────────────────────────────────┘  │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  PROGRESSION DOMAIN                                       │  │
│  │  ┌────────────────────────────────────────────────────┐  │  │
│  │  │  Entities: Player, Character, PassiveTree         │  │  │
│  │  │  Value Objects: Level, StatValue                 │  │  │
│  │  │  Events: LevelUp, PassivePointGained             │  │  │
│  │  └────────────────────────────────────────────────────┘  │  │
│  └──────────────────────────────────────────────────────────┘  │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

---

## 2. CORE DOMAIN ENTITIES

### 2.1 Combat Domain

#### Combatant (Base Entity)

```csharp
public abstract class Combatant : ICombatant
{
    // Identity
    public Guid Id { get; }
    public string Name { get; set; }
    
    // Health
    public float Health { get; set; }
    public float MaxHealth { get; set; }
    public float HealthPercent => Health / MaxHealth;
    
    // Stats
    public Attributes Attributes { get; set; }
    public IStatCollection Stats { get; set; }
    
    // Combat state
    public bool IsAlive => Health > 0;
    public bool IsStunned { get; set; }
    public bool IsFrozen { get; set; }
    
    // Lifecycle
    protected Combatant(string name)
    {
        Id = Guid.NewGuid();
        Name = name;
    }
    
    public void TakeDamage(float damage, DamageType type)
    {
        // Calculate final damage
        // Apply to health
        // Trigger events
        // Handle death
    }
    
    public void Heal(float amount)
    {
        // Apply healing
        // Trigger events
    }
}

public class Player : Combatant
{
    public int Level { get; set; }
    public int Experience { get; set; }
    public int NextLevelExperience { get; set; }
    public List<PassiveNode> ActivePassives { get; set; }
    public List<IItem> EquippedItems { get; set; }
    public float Mana { get; set; }
    public float MaxMana { get; set; }
    public float Energy { get; set; }
    public float MaxEnergy { get; set; }
}

public class Monster : Combatant
{
    public MonsterType Type { get; set; }
    public float Aggression { get; set; }
    public List<StatusEffect> ActiveEffects { get; set; }
    
    public void OnDamageTaken(float damage, DamageType type)
    {
        // Handle damage
        // Trigger AI response
    }
}

public class Boss : Monster
{
    public BossPhase CurrentPhase { get; set; }
    public List<BossPhase> Phases { get; set; }
    
    public void AdvancePhase()
    {
        // Check phase transition
        // Apply new mechanics
    }
}

public enum BossPhase
{
    Phase1, Phase2, Phase3
}

public enum MonsterType
{
    Normal, Elite, Boss
}
```

### 2.2 Skill Domain

#### Skill

```csharp
public class Skill : ISkillData
{
    // Identity
    public string Id { get; set; }
    public string Name { get; set; }
    
    // Metadata
    public List<string> Tags { get; set; }
    public SkillType Type { get; set; }
    
    // Requirements
    public int RequiredLevel { get; set; }
    public int RequiredStrength { get; set; }
    public int RequiredDexterity { get; set; }
    public int RequiredIntelligence { get; set; }
    
    // Resource cost
    public float ResourceCost { get; set; }
    public ResourceType ResourceType { get; set; }
    
    // Timing
    public float Cooldown { get; set; }
    public float CastTime { get; set; }
    
    // Targeting
    public TargetingType Targeting { get; set; }
    public float AreaOfEffect { get; set; }
    
    // Damage
    public float BaseDamage { get; set; }
    public DamageType DamageType { get; set; }
    
    // Effects
    public List<SkillEffect> Effects { get; set; }
    
    // Supported modifiers
    public List<ModifierCategory> SupportedModifiers { get; set; }
    
    public bool IsCompatible(string supportId)
    {
        // Check tag compatibility
        // Check exclusion rules
    }
}

public enum SkillType
{
    Active, Support, Passive
}

public enum TargetingType
{
    SingleTarget,
    Area,
    Projectile,
    AoECircle,                                                         // D-T08 casing
    Line,
    Cone
}

public enum ResourceType
{
    Mana, Energy, Life, None
}

public class SkillEffect
{
    public EffectType Type { get; set; }
    public float Value { get; set; }
    public float Duration { get; set; }
    public List<string> Parameters { get; set; }
}

public enum EffectType
{
    Damage,
    Heal,
    Buff,
    Debuff,
    DoT,
    Stun,
    Slow,
    Freeze
}
```

### 2.3 Item Domain

#### Item

```csharp
public class Item : IItem
{
    // Identity
    public string Id { get; set; }
    public string Name { get; set; }
    
    // Base properties
    public string BaseTypeId { get; set; }
    public Rarity Rarity { get; set; }
    public ItemSlot Slot { get; set; }
    
    // Stats
    public IStatCollection Stats { get; set; }
    
    // Requirements
    public int RequiredLevel { get; set; }
    public int RequiredStrength { get; set; }
    public int RequiredDexterity { get; set; }
    public int RequiredIntelligence { get; set; }
    
    // Affixes
    public List<ItemAffix> Affixes { get; set; }
    public List<ModifierData> ImplicitModifiers { get; set; }
    public List<ModifierData> ExplicitModifiers { get; set; }
    
    // Lifecycle
    public bool IsEquipped { get; set; }
    public Guid EquippedBy { get; set; }
    
    public bool CanEquip(ICombatant character)
    {
        // Check level requirement
        // Check attribute requirements
        // Check if already equipped
    }
}

public enum Rarity
{
    Common, Magic, Rare, Unique
}

public enum ItemSlot
{
    MainHand, OffHand, Helm, Chest, Gloves, Boots,
    Amulet, RingLeft, RingRight, Quiver
}

public class ItemAffix
{
    public AffixType Type { get; set; }
    public string Value { get; set; }
    public float StatValue { get; set; }
}

public enum AffixType
{
    Prefix, Suffix
}
```

### 2.4 Progression Domain

#### Player / Character

```csharp
public class Character : ICharacter
{
    // Identity
    public Guid Id { get; set; }
    public string Name { get; set; }
    
    // Movement & Progression
    public float BaseMoveSpeed { get; set; } = 4.0f;                  // 4.0 m/s = 256 px/s [D-T10]
    public int Level { get; set; }
    public int MaxLevel { get; set; } = 80;                           // D-P01
    public long Experience { get; set; }                              // cumulative total, 12 §1.2
    public int NextLevelExperience => (int)Math.Round(100 * Math.Pow(Level, 1.8)); // D-P07
    public float ExperienceProgress                                   // normalized [0.0, 1.0) [X43 fixed]
    {
        get
        {
            if (Level >= MaxLevel) return 1.0f;
            long levelFloor = CumulativeXPFor(Level);
            long xpIntoLevel = Math.Max(0, Experience - levelFloor);
            return Math.Clamp(xpIntoLevel / (float)NextLevelExperience, 0f, 1f);
        }
    }
    
    // Attributes
    public Attributes Attributes { get; set; }
    
    // Passives
    public PassiveTree PassiveTree { get; set; }
    public List<PassiveNode> ActivePassives { get; set; }
    public int PassivePointsSpent { get; set; }
    public int PassivePointsEarned => (Level + 1) / 2;                 // ceil(Level/2), see 12 §4.1 [D-P02]
    public int PassivePointsAvailable => PassivePointsEarned - PassivePointsSpent;
    
    // Specialization
    public int SpecializationPoints { get; set; }                      // +1 per level after 10, see 12 §5 [D-P04]
    public List<SpecializationPoint> ActiveSpecializations { get; set; }
    
    // Skills
    public Dictionary<string, SkillData> KnownSkills { get; set; }
    public Dictionary<string, SkillGem> ActiveSkillGems { get; set; }
    
    // Inventory
    public Inventory Inventory { get; set; }
    
    // Equipment
    public Dictionary<ItemSlot, IItem> EquippedItems { get; set; }
    
    // Lifecycle
    public void LevelUp()
    {
        Level++;
        // Passive points are derived from Level (PassivePointsEarned) — never incremented here.
        if (Level > 10) SpecializationPoints++;                        // 12 §5 [D-P04]
        // Apply level bonus: +4 Life, +2 Mana, +3 attribute points — see 12 §2 [D-P06]
    }
    
    public void GainExperience(long amount)
    {
        Experience += amount;
        while (Level < MaxLevel && Experience >= CumulativeXPFor(Level + 1))
        {
            LevelUp();                                                 // handles multi-level-ups per call
        }
    }

    private long CumulativeXPFor(int level)
    {
        long total = 0;
        for (int l = 1; l < level; l++) total += (long)Math.Round(100 * Math.Pow(l, 1.8));
        return total;
    }
}

public class Attributes
{
    public int Strength { get; set; }
    public int Dexterity { get; set; }
    public int Intelligence { get; set; }
    
    public void ApplyPassive(float multiplier)
    {
        Strength = (int)(Strength * multiplier);
        Dexterity = (int)(Dexterity * multiplier);
        Intelligence = (int)(Intelligence * multiplier);
    }
}

public class PassiveTree
{
    public List<PassiveNode> Nodes { get; set; }
    public Dictionary<string, bool> NodeTaken { get; set; }           // ContentId string [D-T11, X42]

    public bool CanTakeNode(string nodeId)
    {
        // Check prerequisites
        // Check alternatives
    }

    public void TakeNode(string nodeId)
    {
        // Mark node as taken
        // Apply node effects
        // Handle alternatives
    }
}

public class PassiveNode
{
    public string Id { get; set; }                                     // e.g. "PNS001" [D-T11, X42]
    public string Name { get; set; }
    public NodePrerequisite Prerequisite { get; set; }
    public NodeAlternative Alternative { get; set; }
    public List<ModifierData> Effects { get; set; }
    public bool IsTaken { get; set; }
}

public enum NodePrerequisite
{
    None, Linked, Alternative
}

public class NodeAlternative
{
    public List<string> AlternativeNodes { get; set; }                 // e.g. ["PNS012"]
}
```

---

## 3. VALUE OBJECTS

### 3.1 Stats and Damage

```csharp
// Immutable value objects

public struct DamageValue
{
    public float Value { get; set; }
    public DamageType Type { get; set; }
    public bool IsCritical { get; set; }
    public float CriticalMultiplier { get; set; }
    
    public static DamageValue Zero => new() { Value = 0 };
}

public struct ResistanceValue
{
    public float PhysicalResistance { get; set; }
    public float FireResistance { get; set; }
    public float ColdResistance { get; set; }
    public float LightningResistance { get; set; }
    public float AcidResistance { get; set; }
    public float ChaosResistance { get; set; }
    
    public float GetResistance(DamageType type)
    {
        return type switch
        {
            DamageType.Physical => PhysicalResistance,
            DamageType.Fire => FireResistance,
            DamageType.Cold => ColdResistance,
            DamageType.Lightning => LightningResistance,
            DamageType.Acid => AcidResistance,
            DamageType.Chaos => ChaosResistance,
            _ => 0
        };
    }
}

public struct StatCollection : IStatCollection
{
    // Base stats
    public float Health { get; set; }
    public float EnergyShield { get; set; }                           // defensive buffer, D-P08/D-T06
    public float Mana { get; set; }
    public float Strength { get; set; }
    public float Dexterity { get; set; }
    public float Intelligence { get; set; }
    
    // Combat stats
    public float Damage { get; set; }
    public float AttackSpeed { get; set; }
    public float CriticalChance { get; set; }
    public float CriticalMultiplier { get; set; }
    
    // Resistance
    public float PhysicalResistance { get; set; }
    public float FireResistance { get; set; }
    public float ColdResistance { get; set; }
    public float LightningResistance { get; set; }
    public float AcidResistance { get; set; }
    public float ChaosResistance { get; set; }
    
    // Derived
    public float EHP => Health + EnergyShield;                         // D-T06 (was Health*(1+Mana*0.5) — wrong)
    public float DPS => Damage * AttackSpeed;
    
    // Copy constructor
    public StatCollection(StatCollection other)
    {
        // Copy all fields
    }
    
    // Apply modifier
    public void ApplyModifier(ModifierData modifier)
    {
        // Apply based on modifier type
    }
}

public struct ModifierData
{
    public string Id { get; set; }
    public ModifierType Type { get; set; }
    public ModifierMode Mode { get; set; }                             // D-C03 [X10 fixed]
    public string AppliesTo { get; set; }
    public float Value { get; set; }
    public float Priority { get; set; }

    public void Apply(StatCollection stats)
    {
        // Aggregate Added flat sums, summed (1 + ΣInc - ΣRed), and Π(1 + Moreᵢ) * Π(1 - Lessⱼ)
    }
}

public enum ModifierMode
{
    Added,
    Increased,
    Reduced,
    More,
    Less
}

public enum ModifierType
{
    DamageMultiplier,
    DamageAdded,
    DamageConversion,
    DamageOverTime,
    DamageOverTimeMultiplier,
    ResistancePenetration,
    CriticalMultiplier,
    CriticalChance,
    AttackSpeed,
    SpellSpeed,
    Health,
    Mana,
    EnergyShield,
    Strength,
    Dexterity,
    Intelligence,
    ResourceCost,
    CooldownReduction,
    PhysicalResistance,
    FireResistance,
    ColdResistance,
    LightningResistance,
    AcidResistance,
    ChaosResistance,
    AllElementalResistance,
    Evasion,
    Accuracy,
    BlockChance,
    BlockEffectiveness
}
```

---

## 4. AGGREGATES

### 4.1 Combat Aggregate

```
┌─────────────────────────────────────────────────────────────┐
│                    Combat Aggregate                          │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Combatant (Root)                                           │
│  │                                                           │
│  ├─ Health (Value Object)                                  │
│  ├─ Stats (Value Object)                                   │
│  │   └─ Modifiers (List)                                   │
│  │                                                         │
│  ├─ Status Effects (List)                                  │
│  │   └─ DoT Effects                                        │
│  │                                                         │
│  └─ Events (Published)                                     │
│      ├─ OnHit                                              │
│      ├─ OnCritical                                          │
│      ├─ OnKill                                              │
│      └─ OnDamageTaken                                       │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 4.2 Skill Aggregate

```
┌─────────────────────────────────────────────────────────────┐
│                     Skill Aggregate                          │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Skill (Root)                                                │
│  │                                                           │
│  ├─ SkillData (Value Object)                               │
│  │   ├─ Base Damage                                         │
│  │   ├─ Cooldown                                            │
│  │   └─ Resource Cost                                       │
│  │                                                         │
│  ├─ Support Gems (List)                                     │
│  │   └─ SupportData                                         │
│  │                                                         │
│  ├─ Execution State                                         │
│  │   ├─ Cooldown Remaining                                  │
│  │   └─ Ready                                              │
│  │                                                         │
│  └─ Effects (Applied)                                       │
│      └─ Status Effects                                      │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 4.3 Item Aggregate

```
┌─────────────────────────────────────────────────────────────┐
│                     Item Aggregate                           │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Item (Root)                                                 │
│  │                                                           │
│  ├─ Base Type (Value Object)                               │
│  ├─ Rarity (Value Object)                                  │
│  ├─ Stats (Value Object)                                   │
│  │   └─ Implicit Modifiers                                  │
│  │   └─ Explicit Modifiers                                  │
│  │                                                         │
│  ├─ Affixes (List)                                          │
│  │   ├─ Prefixes                                           │
│  │   └─ Suffixes                                            │
│  │                                                         │
│  └─ Equipment State                                         │
│      ├─ Is Equipped                                         │
│      └─ Equipped By (Combatant ID)                         │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 4.4 Player Aggregate

```
┌─────────────────────────────────────────────────────────────┐
│                   Player Aggregate                           │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Player (Root)                                               │
│  │                                                           │
│  ├─ Character Stats (Value Object)                         │
│  │   ├─ Level                                               │
│  │   ├─ Experience                                          │
│  │   └─ Attributes                                          │
│  │                                                         │
│  ├─ Passive Tree (Aggregate Root)                          │
│  │   └─ Active Passives (List)                            │
│  │                                                         │
│  ├─ Skill Gems (Dictionary)                                │
│  │   └─ Active Skill + Supports                            │
│  │                                                         │
│  ├─ Inventory (Aggregate)                                  │
│  │   └─ Items (List)                                       │
│  │                                                         │
│  └─ Equipment (Dictionary)                                 │
│      └─ Equipped Items by Slot                             │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 5. DOMAIN EVENTS

### 5.1 Combat Events

```csharp
public abstract class DomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public double OccurredAtGameTime { get; }   // game clock seconds (D-T03) [X16-adjacent fix]
}

// Combat Events
public class OnHitEvent : DomainEvent
{
    public Guid AttackerId { get; set; }
    public Guid DefenderId { get; set; }
    public float Damage { get; set; }
    public DamageType DamageType { get; set; }
    public bool IsCritical { get; set; }
}

public class OnCriticalEvent : DomainEvent
{
    public Guid AttackerId { get; set; }
    public Guid DefenderId { get; set; }
    public float Damage { get; set; }
    public float CriticalMultiplier { get; set; }
}

public class OnKillEvent : DomainEvent
{
    public Guid KillerId { get; set; }
    public Guid VictimId { get; set; }
    public float DamageToKill { get; set; }
    public int KillCount { get; set; }
}

public class OnDamageTakenEvent : DomainEvent
{
    public Guid TargetId { get; set; }
    public float Damage { get; set; }
    public DamageType DamageType { get; set; }
    public Guid AttackerId { get; set; }
}
```

### 5.2 Skill Events

```csharp
public class SkillCastEvent : DomainEvent
{
    public Guid CasterId { get; set; }
    public string SkillId { get; set; }
    public Guid TargetId { get; set; }
    public float ResourceCost { get; set; }
}

public class SkillCompletedEvent : DomainEvent
{
    public Guid CasterId { get; set; }
    public string SkillId { get; set; }
    public float DamageDealt { get; set; }
    public List<Guid> AffectedTargets { get; set; }
}
```

### 5.3 Progression Events

```csharp
public class LevelUpEvent : DomainEvent
{
    public Guid PlayerId { get; set; }
    public int OldLevel { get; set; }
    public int NewLevel { get; set; }
    public int ExperienceGained { get; set; }
}

public class PassivePointGainedEvent : DomainEvent
{
    public Guid PlayerId { get; set; }
    public int PointsAvailable { get; set; }
}

public class SpecializationPointGainedEvent : DomainEvent
{
    public Guid PlayerId { get; set; }
    public int PointsAvailable { get; set; }
}
```

---

## 6. DEPENDENCY GRAPH

### 6.1 Core Dependencies

```
                    ┌─────────────────┐
                    │   Content Layer  │
                    │   (JSON Data)    │
                    └────────┬─────────┘
                             │
                             ▼
                    ┌─────────────────┐
                    │  Validation     │
                    │  (JSON Schema)  │
                    └────────┬────────┘
                             │
                             ▼
                    ┌─────────────────┐
                    │   Modifier      │
                    │   Engine        │
                    └────────┬────────┘
                             │
        ┌────────────────────┼────────────────────┐
        │                    │                    │
        ▼                    ▼                    ▼
┌───────────────┐   ┌───────────────┐   ┌───────────────────┐
│  Combat Core  │   │   Skill       │   │   Item/Passive    │
│  (No Godot)   │   │   Engine      │   │   System          │
└───────────────┘   └───────────────┘   └───────────────────┘
```

### 6.2 Gameplay Layer Dependencies

```
                    ┌─────────────────────────┐
                    │     Combat Core          │
                    │  (No external deps)     │
                    └───────────┬──────────────┘
                                │
         ┌──────────────────────┼──────────────────────┐
         │                      │                      │
         ▼                      ▼                      ▼
┌─────────────────┐   ┌─────────────────┐   ┌─────────────────┐
│   Entity        │   │   Event System  │   │   Modifier      │
│   System        │   │                 │   │   Engine        │
└─────────────────┘   └─────────────────┘   └─────────────────┘
         │                      │                      │
         └──────────┬───────────┴──────────┬───────────┘
                    │                      │
                    ▼                      ▼
         ┌─────────────────┐   ┌─────────────────┐
         │   Status        │   │   Passive Tree  │
         │   Effect        │   │   System        │
         └─────────────────┘   └─────────────────┘
```

### 6.3 Cross-Cutting Dependencies

```
┌─────────────────────────────────────────────────────────────────┐
│                    Cross-Cutting Dependencies                    │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  All Gameplay Modules use:                                      │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Modifier Engine                                          │  │
│  │  - Shared stat calculation                               │  │
│  │  - Modifier application/removal                          │  │
│  │  - Priority-based ordering                               │  │
│  └──────────────────────────────────────────────────────────┘  │
│                                                                 │
│  Combat Core, Skill Engine, Item System all depend on:        │
│  - Modifier Engine (for stat calculations)                     │
│  - Event System (for trigger/proc handling)                   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

---

## 7. INTERFACE ASSIGNMENTS

### 7.1 Core Interfaces

| Interface | Assigned To | Implementation |
|-----------|-------------|----------------|
| IGameEntity | Entity System | Entity class |
| ICombatant | Combat Domain | Player, Monster, Boss classes |
| IModifier | Modifier Engine | ConcreteModifier classes |
| IEventHandler | Event System | EventHandler classes |

### 7.2 Domain Interfaces

| Interface | Assigned To | Implementation |
|-----------|-------------|----------------|
| ISkillData | Skill Domain | Skill class |
| IItem | Item Domain | Item class |
| ICharacter | Progression Domain | Character class |
| IStatCollection | Stat System | StatCollection struct |

### 7.3 No Godot Dependencies

**Rule:** No interface in the Gameplay Layer may depend on Godot types.

**Exception:** Godot adapters in separate namespace provide one-way communication:
- `Godot.InputHandler` → `IGameEntity.OnInput`
- `Godot.RenderHook` → `IGameEntity.OnRender`

---

## APPENDIX A: GUIDANCE

### 7.1 Entity Creation Pattern

```csharp
// Use factory pattern for entity creation
public class EntityFactory
{
    private readonly EntityPool<Combatant> _combatantPool;
    
    public Combatant CreateCombatant(string name)
    {
        var entity = _combatantPool.Rent();
        entity.Name = name;
        entity.Initialize();
        return entity;
    }
}
```

### 7.2 Event Publishing Pattern

```csharp
// Publish domain events through event system
public class Combatant
{
    private readonly EventSystem<DomainEvent> _eventSystem;
    
    public void TakeDamage(float damage, DamageType type)
    {
        var eventData = new OnDamageTakenEvent
        {
            TargetId = Id,
            Damage = damage,
            DamageType = type
        };
        
        _eventSystem.Invoke(eventData);
    }
}
```

---

*Document maintained by development team. Last updated: 2026-01-01*
