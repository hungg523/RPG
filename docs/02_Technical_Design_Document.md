# TECHNICAL DESIGN DOCUMENT
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Executive Summary](#1-executive-summary)
2. [Technology Stack](#2-technology-stack)
3. [System Architecture](#3-system-architecture)
4. [Component Design](#4-component-design)
5. [Data Flow](#5-data-flow)
6. [Performance Considerations](#6-performance-considerations)
7. [Testing Strategy](#7-testing-strategy)
8. [Development Workflow](#8-development-workflow)
9. [Risk Mitigation](#9-risk-mitigation)
10. [Acceptance Criteria](#10-acceptance-criteria)

---

## 1. EXECUTIVE SUMMARY

This document describes the technical architecture for the ARPG framework. The system is designed to be data-driven, simulation-first, and mod-friendly, with a clear separation between gameplay logic and engine integration.

**Key Architectural Decisions:**
- Pure C# combat core independent of Godot
- JSON-based content with schema validation
- Event-driven architecture for flexibility
- Simulation-first testing approach
- Modular, composable systems

---

## 2. TECHNOLOGY STACK

### 2.1 Core Technologies

| Component | Technology | Rationale |
|-----------|------------|-----------|
| Game Engine | Godot 4.x (with C#) | Open-source, .NET support, isometric-friendly |
| Gameplay Runtime | C# (.NET 8) | Performance, type safety, Godot integration |
| Combat Simulation | Pure C# (.NET 8) | Engine-independent, standalone testing |
| Content Format | JSON | Human-readable, tool-friendly |
| Validation | JSON Schema | Schema-driven validation |
| Version Control | Git | Industry standard |
| Build System | Godot's Build System | Native integration |
| Testing | xUnit + Moq | Unit, integration, simulation tests |

### 2.2 .NET Version Selection

**Godot 4.x C# Support:**
- Godot 4.x uses Mono/.NET runtime
- Recommended: .NET 6 or .NET 7 for Godot 4.2+
- Avoid: .NET Framework 4.6+ (too old, incompatible)

**Decision:** Use .NET 8 for development, target Godot 4.3+ for best compatibility.

### 2.3 Tooling Stack

| Category | Tool | Purpose |
|----------|------|---------|
| Version Control | Git | Source control |
| Code Editor | VS Code / Rider | Development |
| Documentation | Markdown | Documentation |
| Design | Draw.io / Excalidraw | Architecture diagrams |
| Content Validation | JSON Schema Validator | Content validation |
| Profiling | Godot Profiler | Performance analysis |
| Combat Simulator | Standalone .NET Console App | Damage testing |

---

## 3. SYSTEM ARCHITECTURE

### 3.1 High-Level Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                         PRESENTATION LAYER                           │
│  ┌─────────────────────────────────────────────────────────────┐   │
│  │                    Godot Integration                         │   │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │   │
│  │  │   Camera    │  │   UI        │  │   Animation/VFX     │  │   │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘  │   │
│  └─────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────────┐
│                         GAMEPLAY LAYER                              │
│  ┌─────────────────────────────────────────────────────────────┐   │
│  │                    Runtime Core                              │   │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐   │   │
│  │  │  Entity  │  │ Modifier │  │  Combat  │  │  Event   │   │   │
│  │  │  System  │  │   Engine │  │  Engine  │  │   System │   │   │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘   │   │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐   │   │
│  │  │  Skill   │  │  Item    │  │  Passive │  │  Status  │   │   │
│  │  │   Engine │  │   System │  │  Tree    │  │  Effect  │   │   │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘   │   │
│  └─────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────────┐
│                         CONTENT LAYER                              │
│  ┌─────────────────────────────────────────────────────────────┐   │
│  │                    JSON Content                              │   │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐   │   │
│  │  │   Skills │  │  Supports│  │  Items   │  │  Passives│   │   │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘   │   │
│  └─────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────────┐
│                        VALIDATION LAYER                            │
│  ┌─────────────────────────────────────────────────────────────┐   │
│  │                    JSON Schema Validator                      │   │
│  │  ┌───────────────────────────────────────────────────────┐   │   │
│  │  │   Schema Definitions + Custom Validators               │   │   │
│  │  └───────────────────────────────────────────────────────┘   │   │
│  └─────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────────┐
│                        SIMULATION LAYER                            │
│  ┌─────────────────────────────────────────────────────────────┐   │
│  │                   Combat Simulator                           │   │
│  │  ┌───────────────────────────────────────────────────────┐   │   │
│  │  │   Pure C# Combat Logic (No Godot Dependencies)         │   │
│  │  └───────────────────────────────────────────────────────┘   │   │
│  └─────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
```

### 3.2 Module Dependencies

```
                    ┌─────────────┐
                    │   Content    │
                    │   (JSON)     │
                    └─────────────┘
                            ▲
                            │
                    ┌─────────────┐
                    │  Validation  │
                    │   (Schema)   │
                    └─────────────┘
                            │
                    ┌─────────────┐
                    │   Gameplay  │
                    │    Layer    │
                    └─────────────┘
                   /      |      \
                  /       |       \
         ┌──────────┐  ┌────────┐  ┌──────────────┐
         │  Combat  │  │  Skill │  │   Item/Passive│
         │ Simulator │  │  Engine│  │    System    │
         └──────────┘  └────────┘  └──────────────┘
```

### 3.3 Dependency Rules

**Golden Rules:**
1. **Combat Core** has NO dependencies on Godot
2. **Gameplay Layer** depends on Combat Core, not the other way around
3. **Presentation Layer** depends on Gameplay Layer
4. **Content Layer** is independent (pure data)
5. **Validation Layer** depends only on Content Layer

**Anti-Patterns to Avoid:**
- Godot dependencies in combat logic
- Direct UI access from gameplay systems
- Hardcoded content values
- Engine-specific combat calculations

---

## 4. COMPONENT DESIGN

### 4.1 Entity System

**Design Pattern:** Component-based Entity Component System (ECS)

```csharp
// Entity Interface
public interface IGameEntity
{
    Guid Id { get; }
    bool IsAlive { get; }
    void AddComponent<T>(T component);
    T GetComponent<T>() where T : ComponentBase;
    void RemoveComponent<T>() where T : ComponentBase;
}

// Base Component
public abstract class ComponentBase
{
    public Guid EntityId { get; set; }
    public bool IsActive { get; set; }
}

// Example Components
public class HealthComponent : ComponentBase
{
    public int CurrentHealth { get; set; }
    public int MaxHealth { get; set; }
}

public class PositionComponent : ComponentBase
{
    public System.Numerics.Vector2 Position { get; set; }   // [X18 fixed] — Godot.Vector2 only in src/Godot adapters (D-T04)
    public float Rotation { get; set; }
}

public class CombatComponent : ComponentBase
{
    public float Damage { get; set; }
    public float AttackSpeed { get; set; }
    public List<StatusEffect> StatusEffects { get; set; }
}
```

**Entity Manager:**
```csharp
public class EntityManager : IGameEntity
{
    private readonly Dictionary<Guid, IGameEntity> _entities = new();
    private readonly Stack<Guid> _pooledEntities = new();
    
    // Pooling for performance
    public IGameEntity CreateEntity() => _pooledEntities.Pop();
    
    public void ReleaseEntity(IGameEntity entity)
    {
        // Reset and return to pool
    }
}
```

### 4.2 Attribute & Stat System

**Design:** Immutable value objects with fluent composition

```csharp
// Base Stat
public struct StatValue
{
    public float Value { get; set; }
    public float BaseValue { get; set; }
    public float Increased { get; set; }
    public float Reduced { get; set; }
    public float MoreMultiplier { get; set; }

    public float GetFinalValue()
    {
        float more = MoreMultiplier <= 0f ? 1f : MoreMultiplier;
        return (BaseValue + Value) * more * MathF.Max(0f, 1f + Increased - Reduced); // D-C02
    }
}

// Derived Stats
public class DerivedStats
{
    public float EHP => Health + EnergyShield;                         // D-T06 [X02 fixed]
    public float DPS => TotalDamage * AttackSpeed;
    public float DoTDPS => TotalDoT * DoTInterval;
}

// Attribute System
public class Attributes
{
    public int Strength { get; set; }
    public int Dexterity { get; set; }
    public int Intelligence { get; set; }
    
    public void ApplyPassive(float multiplier)
    {
        Strength = (int)(Strength * multiplier);
        // ...
    }
}
```

### 4.3 Modifier Engine

**Design:** Immutable, composable modifiers with priority ordering

```csharp
public interface IModifier
{
    string Id { get; }
    ModifierType Type { get; }
    float Value { get; }
    float Priority { get; }
    void Apply(IStatCollection stats);
    void Remove(IStatCollection stats);
}

public enum ModifierType
{
    DamageMultiplier,
    DamageAdded,
    Resistance,
    ResistancePenetration,
    CriticalMultiplier,
    CriticalChance,
    AttackSpeed,
    // ...
}

// Modifier Application
public class ModifierEngine
{
    private readonly List<IModifier> _modifiers = new();
    private readonly Dictionary<string, IModifier> _byId = new();
    
    public void AddModifier(IModifier modifier)
    {
        _modifiers.Add(modifier);
        _byId[modifier.Id] = modifier;
    }
    
    public void RemoveModifier(string id)
    {
        _byId.Remove(id);
        _modifiers.RemoveAll(m => m.Id == id);
    }
    
    public IStatCollection CalculateStats()
    {
        var stats = new StatCollection();
        foreach (var modifier in _modifiers.OrderBy(m => m.Priority))
        {
            modifier.Apply(stats);
        }
        return stats;
    }
}
```

### 4.4 Combat Engine

**Design:** Pure C#, engine-independent

```csharp
// Damage Types
public enum DamageType
{
    Physical, Fire, Cold, Lightning, Acid, Chaos
}

// Hit Result
public class HitResult
{
    public DamageType Type { get; set; }
    public float BaseDamage { get; set; }
    public float FinalDamage { get; set; }
    public bool IsCritical { get; set; }
    public float CriticalMultiplier { get; set; }
    public List<StatusEffect> AppliedEffects { get; set; }
}

// Combat Calculator (Pure C#)
public class CombatCalculator
{
    private readonly IModifierEngine _modifierEngine;
    
    public HitResult CalculateHit(
        DamageType damageType,
        float baseDamage,
        ICombatant attacker,
        ICombatant defender)
    {
        // 1. Apply modifiers
        // 2. Calculate base damage
        // 3. Apply resistance
        // 4. Apply critical
        // 5. Return HitResult
    }
}

// Combatant Interface (D-T05)
public interface ICombatant
{
    Guid Id { get; }
    bool IsPlayer { get; }
    float Health { get; set; }
    float MaxHealth { get; set; }
    float EnergyShield { get; set; }
    float MaxEnergyShield { get; set; }
    float Damage { get; set; }
    float Accuracy { get; set; }
    float Evasion { get; set; }
    float CritAvoidance { get; set; }
    float BlockChance { get; set; }
    float BlockEffectiveness { get; set; }
    float GetResistance(DamageType type);
    float GetPenetration(DamageType type);
}
```

### 4.5 Skill Engine

**Design:** Data-driven skill execution with support composition

```csharp
// Skill Data (from JSON)
public class SkillData
{
    public string Id { get; set; }
    public string Name { get; set; }
    public List<string> Tags { get; set; }
    public float BaseDamage { get; set; }
    public float Cooldown { get; set; }
    public float ResourceCost { get; set; }
    public TargetingType Targeting { get; set; }
    public List<EffectData> Effects { get; set; }
}

// Support Data
public class SupportData
{
    public string Id { get; set; }
    public List<string> RequiredTags { get; set; }
    public List<string> ExcludedTags { get; set; }
    public List<ModifierData> Modifiers { get; set; }
}

// Skill Execution — synchronous per D-T02 (no async in combat core) [X17 fixed]
public class SkillExecutor
{
    private readonly ISkillDataLoader _dataLoader;
    private readonly IModifierEngine _modifierEngine;
    
    public SkillResult ExecuteSkill(
        string skillId,
        IReadOnlyList<string> supportIds,      // [X15 fixed: was "string supportIds[]"]
        ICombatant caster,
        ICombatant target)
    {
        // 1. Load skill and supports
        // 2. Validate compatibility
        // 3. Apply support modifiers
        // 4. Execute skill
        // 5. Handle effects
    }
}
```

### 4.6 Event & Trigger System

**Design:** Observer pattern with event budget to prevent loops

```csharp
public interface IEventHandler<T>
{
    void Handle(T @event);
}

public class EventSystem<T> where T : EventBase
{
    private const int MaxEventBudget = 1000;    // D-C18
    private const int MaxRecursionDepth = 10;
    
    private readonly List<IEventHandler<T>> _handlers = new();
    private int _eventBudget;                   // resets EVERY tick [X18/X17 fixed]
    private int _recursionDepth;
    
    public void RegisterHandler(IEventHandler<T> handler)
    {
        _handlers.Add(handler);
    }
    
    public void ResetBudget()                   // called at the start of each combat tick
    {
        _eventBudget = 0;
    }
    
    public void InvokeEvent(T @event)           // synchronous, D-T02
    {
        if (_recursionDepth >= MaxRecursionDepth)
        {
            Debug.LogWarning($"Event dropped: max recursion depth ({MaxRecursionDepth})");  // never throw mid-frame
            return;
        }
        
        if (++_eventBudget > MaxEventBudget)
        {
            Debug.LogWarning($"Event dropped: budget exceeded ({MaxEventBudget}/tick)");
            return;
        }
        
        _recursionDepth++;
        try
        {
            foreach (var handler in _handlers)
            {
                handler.Handle(@event);
            }
        }
        finally
        {
            _recursionDepth--;
        }
    }
}

// Event Types
public class OnHitEvent : EventBase
{
    public ICombatant Attacker { get; set; }
    public ICombatant Defender { get; set; }
    public float Damage { get; set; }
}

public class OnCriticalEvent : EventBase
{
    public ICombatant Attacker { get; set; }
    public ICombatant Defender { get; set; }
    public float Damage { get; set; }
}

public class OnKillEvent : EventBase
{
    public ICombatant Killer { get; set; }
    public ICombatant Victim { get; set; }
}
```

### 4.7 DoT System

**Design:** Tick-based with multiple stack policies

```csharp
public enum DoTStackPolicy
{
    Independent,   // Each stack is separate
    Additive,      // Stacks add to total
    Highest,       // Only highest damage applies
    Limited        // Max stack count
}

public class DoTManager
{
    private const int MaxStacksPerTarget = 20;                         // D-C13 [X41 fixed]
    private const int MaxTotalDoTs = 100;
    private readonly Dictionary<Guid, List<DoTInstance>> _activeDoTs = new();

    public bool ApplyDoT(
        Guid targetId,
        string doTId,
        float damagePerSecond,
        float duration,
        DoTStackPolicy policy)
    {
        if (!_activeDoTs.TryGetValue(targetId, out var targetDoTs))
        {
            targetDoTs = new List<DoTInstance>(MaxStacksPerTarget);
            _activeDoTs[targetId] = targetDoTs;
        }

        if (policy == DoTStackPolicy.Limited || targetDoTs.Count >= MaxStacksPerTarget)
        {
            if (targetDoTs.Count >= MaxStacksPerTarget) return false;  // D-C13: reject at cap
        }

        var instance = new DoTInstance
        {
            TargetId = targetId,
            DoTId = doTId,
            Damage = damagePerSecond,
            Duration = duration,
            Policy = policy,
            AppliedAt = _gameClock.Seconds      // game clock (D-T03) [X16 fixed]
        };

        targetDoTs.Add(instance);
        return true;
    }

    public void Tick(float deltaTime)
    {
        var now = _gameClock.Seconds;           // never DateTime.UtcNow [D-T03]
        foreach (var kvp in _activeDoTs)
        {
            var list = kvp.Value;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (now - list[i].AppliedAt > list[i].Duration)
                {
                    list.RemoveAt(i);
                    continue;
                }
                ProcessDoT(kvp.Key, list[i], deltaTime);
            }
        }
    }

    private void ProcessDoT(Guid targetId, DoTInstance instance, float deltaTime)
    {
        // Apply DoT damagePerSecond * deltaTime based on policy
    }
}
```

### 4.8 Item System

**Design:** Data-driven with affix composition

```csharp
public enum Rarity
{
    Common, Magic, Rare, Unique
}

public class ItemData
{
    public string Id { get; set; }
    public string BaseTypeId { get; set; }
    public Rarity Rarity { get; set; }
    public List<ModifierData> ImplicitModifiers { get; set; }
    public List<ModifierData> ExplicitModifiers { get; set; }
    public List<ModifierData> UniqueEffects { get; set; }
}

public class ItemGenerator
{
    private readonly IModifierEngine _modifierEngine;
    
    public ItemData GenerateItem(ItemTemplate template)
    {
        var item = new ItemData
        {
            Id = GenerateId(),
            BaseTypeId = template.BaseTypeId,
            Rarity = template.Rarity,
            ImplicitModifiers = LoadImplicitModifiers(template.BaseTypeId)
        };
        
        // Generate affixes based on rarity (D-I01)
        switch (template.Rarity)
        {
            case Rarity.Common:
                item.ExplicitModifiers = GenerateAffixes(prefixes: 2, suffixes: 1, maxTier: 4);
                break;
            case Rarity.Magic:
                item.ExplicitModifiers = GenerateAffixes(prefixes: 3, suffixes: 1, minTier: 3, maxTier: 4);
                break;
            case Rarity.Rare:
                item.ExplicitModifiers = GenerateAffixes(prefixes: 2, suffixes: 2, minTier: 1, maxTier: 2);
                break;
            // Unique uses fixed authored modifiers (no affix generation)
        }
        
        return item;
    }
}
```

---

## 5. DATA FLOW

### 5.1 Content Loading Pipeline

```
┌──────────────┐    ┌──────────────┐    ┌──────────────┐
│  JSON Files  │───▶│  JSON Schema  │───▶│  Validation  │
│              │    │   Validator   │    │   Errors     │
└──────────────┘    └──────────────┘    └──────────────┘
                                               │
                                               ▼
                                        ┌──────────────┐
                                        │   Runtime     │
                                        │   Objects     │
                                        └──────────────┘
                                               │
                                               ▼
                                        ┌──────────────┐
                                        │   Gameplay    │
                                        │   Systems     │
                                        └──────────────┘
```

### 5.2 Combat Calculation Flow

```
1. Skill Execution
   │
   ▼
2. Load Skill Data + Support Data
   │
   ▼
3. Validate Compatibility
   │
   ▼
4. Apply Support Modifiers
   │
   ▼
5. Calculate Base Damage
   │
   ▼
6. Apply Increased/Reduced Modifiers
   │
   ▼
7. Calculate Resistance
   │
   ▼
8. Apply Penetration
   │
   ▼
9. Apply Critical Multiplier
   │
   ▼
10. Final Damage
    │
    ▼
11. Trigger Events (OnHit, OnCritical, etc.)
```

### 5.3 Event Flow

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│   Skill      │────▶│   Combat     │────▶│   Event      │
│   Executor   │     │   Calculator │     │   Handlers    │
└──────────────┘     └──────────────┘     └──────────────┘
                                    │
                                    ▼
                              ┌──────────────┐
                              │   Triggers    │
                              │   (Procs)     │
                              └──────────────┘
```

---

## 6. PERFORMANCE CONSIDERATIONS

### 6.1 Optimization Strategies

**Entity Pooling:**
```csharp
public class EntityPool<T> where T : IGameEntity
{
    private readonly Stack<T> _pool = new();
    private readonly int _poolSize = 1000;
    
    public T Rent()
    {
        return _pool.Count > 0 ? _pool.Pop() : CreateNew();
    }
    
    public void Return(T entity)
    {
        Reset(entity);
        _pool.Push(entity);
    }
}
```

**DoT Cleanup:**
- Remove expired DoTs every tick
- Group DoTs by target for efficient iteration
- Use weak references for long-running effects

**Garbage Collection:**
- Avoid allocations in hot paths (combat ticks)
- Use structs for value types (stats, damage)
- Pre-allocate frequently-used collections

**Spatial Partitioning:**
- Grid-based for 2D isometric
- Quadtree for dynamic enemies
- Culling for off-screen entities

### 6.2 Performance Targets

| Metric | Target | Measurement |
|--------|--------|-------------|
| FPS | 60 | Godot Profiler |
| Combat Tick | < 1ms | Benchmark |
| Entity Count | 500+ | Stress test |
| DoT Count | 100+ | Stress test |
| Memory Usage | < 500MB | Profiler |

### 6.3 Profiling Tools

- **Godot Profiler:** Frame-by-frame analysis
- **dotTrace:** .NET-specific profiling
- **BenchmarkDotNet:** Unit test performance
- **Custom Metrics:** Combat-specific counters

---

## 7. TESTING STRATEGY

### 7.1 Test Types

**Unit Tests:**
- Individual component logic
- Modifier calculations
- Damage formulas
- Expected: 90%+ coverage for core systems

**Integration Tests:**
- Skill + Support + Item interactions
- Multi-component workflows
- Expected: Critical paths only

**Simulation Tests:**
- Combat simulator tests
- DPS calculations
- DoT calculations
- Trigger resolution

**Performance Tests:**
- Entity count stress
- DoT count stress
- Memory leak detection

### 7.2 Test Structure

```
Tests/
├── Unit/
│   ├── Combat/
│   │   ├── DamageCalculatorTests.cs
│   │   ├── ResistanceTests.cs
│   │   └── CriticalTests.cs
│   ├── Modifier/
│   │   ├── ModifierEngineTests.cs
│   │   └── ModifierApplicationTests.cs
│   └── Entity/
│       └── EntityManagerTests.cs
├── Integration/
│   ├── SkillSystemTests.cs
│   ├── ItemSystemTests.cs
│   └── CombatIntegrationTests.cs
├── Simulation/
│   ├── CombatSimulatorTests.cs
│   └── DPSCalculatorTests.cs
└── Performance/
    ├── EntityPoolStressTests.cs
    └── DoTStressTests.cs
```

### 7.3 Test Data

- Use JSON content files for test data
- Pre-validated schemas
- Deterministic seed for reproducibility

---

## 8. DEVELOPMENT WORKFLOW

### 8.1 Git Workflow

**Branching:**
```
main (production)
├── feature/xxx-combat-core
├── feature/yyy-skill-engine
├── bugfix/zzz-damage-calc
└── content/aaa-new-skill
```

**Commit Cadence:**
- Commit after each verified task
- Per-feature commits (no big merges)
- Clear, descriptive commit messages

### 8.2 Content Workflow

```
1. Create JSON file
2. Validate with schema
3. Run simulation tests
4. Integrate into game
5. Verify in gameplay
```

### 8.3 Build Process

```bash
# Validate content
dotnet run --project ContentValidator

# Build game
godot --build

# Run tests
dotnet test

# Run combat simulator
dotnet run --project CombatSimulator
```

---

## 9. RISK MITIGATION

### 9.1 Technical Risks

| Risk | Impact | Mitigation |
|------|--------|------------|
| Godot C# compatibility issues | High | Early prototype, maintain compatibility matrix |
| Performance with many entities | Medium | Entity pooling, spatial culling |
| DoT memory leaks | High | Strict cleanup, profiling |
| Trigger loops | High | Event budget, recursion limit |
| JSON content errors | Medium | Schema validation, error reporting |

### 9.2 Design Risks

| Risk | Impact | Mitigation |
|------|--------|------------|
| Overly complex skill system | High | Limit to 10 skills for vertical slice |
| Itemization bloat | Medium | Affix-based, not hardcoded |
| Balance difficulties | High | Combat simulator for testing |
| Endgame progression unclear | Medium | Playtest, iterate |

### 9.3 Schedule Risks

| Risk | Impact | Mitigation |
|------|--------|------------|
| Scope creep | High | Strict vertical slice definition |
| Godot learning curve | Medium | Early Godot prototype |
| Testing time | High | Simulation-first approach |

---

## 10. ACCEPTANCE CRITERIA

> **[X30] Informational summary only — `10_Acceptance_Criteria.md` is authoritative**
> (rule 1.3 in `00`). Where any line here differs from `10`, `10` wins.

### 10.1 Technical Acceptance

- [ ] All unit tests passing (90%+ coverage for core systems)
- [ ] Combat simulator functional and accurate
- [ ] No memory leaks detected in stress tests
- [ ] 60 FPS on target hardware
- [ ] Content validation working end-to-end
- [ ] No hardcoded content values in combat core

### 10.2 Architecture Acceptance

- [ ] Combat core has no Godot dependencies
- [ ] All content is JSON-based
- [ ] Schema validation prevents runtime errors
- [ ] Systems are composable and reusable
- [ ] Clear separation between presentation and gameplay

### 10.3 Content Acceptance

- [ ] All 10 active skills functional
- [ ] All 12 support gems functional
- [ ] All 40 passive nodes in tree
- [ ] All 30 items generatable
- [ ] All 5 monster types functional
- [ ] Boss with 3 phases working
- [ ] Save/load complete

---

## APPENDIX A: FILE STRUCTURE

```
E:\15. Other\RPG\
├── src/
│   ├── Core/
│   │   ├── Entity/
│   │   │   ├── IGameEntity.cs
│   │   │   ├── ComponentBase.cs
│   │   │   └── EntityManager.cs
│   │   ├── Combat/
│   │   │   ├── ICombatant.cs
│   │   │   ├── CombatCalculator.cs
│   │   │   ├── HitResult.cs
│   │   │   └── DamageType.cs
│   │   ├── Modifier/
│   │   │   ├── IModifier.cs
│   │   │   ├── ModifierEngine.cs
│   │   │   └── ModifierType.cs
│   │   ├── Event/
│   │   │   ├── IEventHandler.cs
│   │   │   ├── EventSystem.cs
│   │   │   └── EventBase.cs
│   │   └── Status/
│   │       ├── StatusEffect.cs
│   │       └── DoTManager.cs
│   ├── Skills/
│   │   ├── ISkillExecutor.cs
│   │   ├── SkillData.cs
│   │   ├── SupportData.cs
│   │   └── SkillExecutor.cs
│   ├── Items/
│   │   ├── ItemData.cs
│   │   ├── ItemGenerator.cs
│   │   └── Rarity.cs
│   ├── Content/
│   │   ├── IContentLoader.cs
│   │   ├── JSONContentLoader.cs
│   │   └── Schema/
│   │       ├── SkillSchema.json
│   │       └── ItemSchema.json
│   ├── Godot/
│   │   ├── GodotEntityAdapter.cs
│   │   ├── GodotCombatAdapter.cs
│   │   └── GodotInputHandler.cs
│   └── Tests/
│       ├── Unit/
│       ├── Integration/
│       └── Performance/
├── content/
│   ├── Skills/
│   ├── Supports/
│   ├── Items/
│   └── Monsters/
├── tests/
├── CombatSimulator/
└── ContentValidator/
```

---

*Document maintained by development team. Last updated: 2026-01-01*
