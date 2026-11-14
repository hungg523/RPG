# RUNTIME ARCHITECTURE SPECIFICATION
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Overview](#1-overview)
2. [Layer Architecture](#2-layer-architecture)
3. [Module Dependencies](#3-module-dependencies)
4. [Interface Definitions](#4-interface-definitions)
5. [Data Flow](#5-data-flow)
6. [Thread Model](#6-thread-model)
7. [Memory Management](#7-memory-management)

---

## 1. OVERVIEW

This document defines the runtime architecture for the ARPG framework. The system is designed as a layered architecture with clear separation between gameplay logic, content, presentation, and validation.

**Key Principles:**
- Combat Core is engine-independent (pure C#)
- All content is data-driven (JSON)
- Systems are composable and reusable
- Clear boundaries between layers

---

## 2. LAYER ARCHITECTURE

### 2.1 Layer Hierarchy

```
┌─────────────────────────────────────────────────────────────┐
│                    PRESENTATION LAYER                        │
│  (Godot-specific - UI, Camera, Animation, VFX)              │
├─────────────────────────────────────────────────────────────┤
│                    GAMEPLAY LAYER                            │
│  (Core game logic - independent of Godot)                   │
│  ┌───────────────────────────────────────────────────────┐  │
│  │                  RUNTIME CORE                          │  │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────┐ │  │
│  │  │  Entity  │  │ Modifier │  │  Combat  │  │ Event│ │  │
│  │  │  System  │  │   Engine │  │  Engine  │  │ System│ │  │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────┘ │  │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────┐ │  │
│  │  │  Skill   │  │  Item    │  │  Passive │  │ Status│ │  │
│  │  │   Engine │  │   System │  │  Tree    │  │ Effect│ │  │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────┘ │  │
│  └───────────────────────────────────────────────────────┘  │
├─────────────────────────────────────────────────────────────┤
│                    CONTENT LAYER                             │
│  (JSON data - validated, deserialized)                      │
├─────────────────────────────────────────────────────────────┤
│                   VALIDATION LAYER                           │
│  (JSON Schema validation before runtime)                     │
└─────────────────────────────────────────────────────────────┘
```

### 2.2 Layer Responsibilities

**Presentation Layer (Godot)**
- Camera control and rendering
- UI rendering and input
- Animation playback
- VFX playback
- Godot-specific hooks

**Gameplay Layer (Core)**
- All game logic
- Combat calculations
- Skill execution
- Item evaluation
- Status effects
- Event handling

**Content Layer (Data)**
- JSON content files
- Content loading
- Content caching

**Validation Layer (Tools)**
- JSON Schema validation
- Custom validation rules
- Error reporting

---

## 3. MODULE DEPENDENCIES

### 3.1 Dependency Graph

```
                    ┌──────────────┐
                    │   Content     │
                    │   (JSON)      │
                    └──────────────┘
                            ▲
                            │
                    ┌──────────────┐
                    │  Validation  │
                    │   Layer      │
                    └──────────────┘
                            │
                    ┌──────────────┐
                    │   Gameplay   │
                    │    Layer     │
                    └──────────────┘
                   /      |      \
                  /       |       \
         ┌──────────┐  ┌────────┐  ┌──────────────┐
         │  Combat  │  │  Skill │  │   Item/Passive│
         │ Simulator │  │  Engine│  │    System    │
         └──────────┘  └────────┘  └──────────────┘
```

### 3.2 Module Interface

| Module | Depends On | Provides | Used By |
|--------|------------|----------|---------|
| Entity System | Modifier Engine, Event System | IGameEntity | Combat, Skill, Item |
| Modifier Engine | None | IModifier | All gameplay modules |
| Combat Engine | Modifier Engine, Event System | ICombatant | Entity, Skill |
| Event System | None | IEventHandler | Combat, Skill, Item |
| Skill Engine | Combat Engine, Event System | ISkillExecutor | Entity, Player |
| Item System | Modifier Engine, Event System | IItem | Entity, Inventory |
| Passive Tree | Modifier Engine, Event System | IPassiveTree | Player, Progression |
| Status Effect | Combat Engine, Event System | IStatusEffect | Entity, Combat |

### 3.3 No-Cycle Guarantee

**Rule:** No module in the Gameplay Layer can directly depend on Godot.

**Exception:** Godot adapters in the `Godot/` folder provide one-way communication:
- Godot → Gameplay: Input, rendering hooks
- Gameplay → Godot: Event callbacks, state updates

---

## 4. INTERFACE DEFINITIONS

### 4.1 Core Interfaces

#### IGameEntity

```csharp
public interface IGameEntity : IDisposable
{
    Guid Id { get; }
    bool IsAlive { get; }
    System.Numerics.Vector2 Position { get; set; }   // [X18 fixed] — D-T04: core uses System.Numerics
    float Rotation { get; set; }
    
    // Component management
    void AddComponent<T>(T component) where T : ComponentBase;
    T GetComponent<T>() where T : ComponentBase;
    void RemoveComponent<T>() where T : ComponentBase;
    bool HasComponent<T>() where T : ComponentBase;
    
    // Lifecycle
    void Initialize();
    void Update(float deltaTime);
    void OnDamageTaken(float damage, DamageType type);
    void OnHeal(float amount);
    void Die();
    
    // Events
    event Action<IGameEntity> OnDeath;
    event Action<IGameEntity, float> OnHealthChanged;
}
```

#### ICombatant

```csharp
public interface ICombatant : IGameEntity
{
    // Stats
    float Health { get; set; }
    float MaxHealth { get; set; }
    float Mana { get; set; }
    float MaxMana { get; set; }
    
    // Combat stats
    float Damage { get; set; }
    ResistanceValue Resistances { get; set; }       // [X19 fixed] — per damage type (D-T05), not one float
    float Accuracy { get; set; }
    float Evasion { get; set; }
    float CritAvoidance { get; set; }
    float BlockChance { get; set; }
    float BlockEffectiveness { get; set; }
    float CriticalChance { get; set; }
    float CriticalMultiplier { get; set; }
    
    // Combat actions
    void Attack(ICombatant target);
    void CastSkill(string skillId, ICombatant target);
    
    // Triggers
    event Action<ICombatant, ICombatant, float> OnHit;
    event Action<ICombatant, ICombatant, float> OnCritical;
    event Action<ICombatant, ICombatant> OnKill;
    event Action<ICombatant, ICombatant, float> OnDamageTaken;
}
```

#### IModifier

```csharp
public interface IModifier
{
    string Id { get; }
    ModifierType Type { get; }
    float Value { get; }
    float Priority { get; }
    string Description { get; }
    
    // Application
    void Apply(IStatCollection stats);
    void Remove(IStatCollection stats);
    bool CanApply(IStatCollection stats);
    
    // Metadata
    List<string> RequiredStats { get; }
    List<string> ExcludedStats { get; }
}

public enum ModifierType
{
    // Damage
    DamageMultiplier,
    DamageAdded,
    DamageConversion,
    
    // Stats
    Health,
    Mana,
    Strength,
    Dexterity,
    Intelligence,
    
    // Combat
    AttackSpeed,
    SpellSpeed,
    CriticalChance,
    CriticalMultiplier,
    
    // Resistance
    Resistance,
    ResistancePenetration,
    
    // Resource
    ResourceCost,
    CooldownReduction
}
```

#### IEventHandler

```csharp
public interface IEventHandler<T> where T : EventBase
{
    void Handle(T @event);
    bool CanHandle(T @event);
    void SetPriority(float priority);
}
```

### 4.2 Combat Interfaces

#### ICombatCalculator

```csharp
public interface ICombatCalculator
{
    // Damage calculation
    HitResult CalculateHit(
        DamageType damageType,
        float baseDamage,
        ICombatant attacker,
        ICombatant defender);
    
    float CalculateResistance(
        DamageType damageType,
        ICombatant defender);
    
    float CalculatePenetration(
        DamageType damageType,
        ICombatant attacker);
    
    // Derived stats
    float CalculateEHP(ICombatant combatant);
    float CalculateDPS(ICombatant combatant);
}

public class HitResult
{
    public DamageType Type { get; set; }
    public float BaseDamage { get; set; }
    public float FinalDamage { get; set; }
    public bool IsCritical { get; set; }
    public float CriticalMultiplier { get; set; }
    public List<StatusEffect> AppliedEffects { get; set; }
    public float HitChance { get; set; }
    public bool HitConfirmed { get; set; }
}

public enum DamageType
{
    Physical, Fire, Cold, Lightning, Acid, Chaos
}
```

### 4.3 Skill Interfaces

#### ISkillExecutor

```csharp
public interface ISkillExecutor
{
    // Execution — synchronous (D-T02) [X17 fixed: was Task<SkillResult> ExecuteAsync]
    SkillResult Execute(
        string skillId,
        IReadOnlyList<string> supportIds,
        ICombatant caster,
        ICombatant target);
    
    // Data
    SkillData GetSkillData(string skillId);
    bool IsCompatible(string skillId, IReadOnlyList<string> supportIds);
    
    // Resource management
    bool CanCast(ICombatant caster);
    void ApplyCooldown(ICombatant caster, float duration);
    void ResetCooldown(ICombatant caster);
    float GetCooldownRemaining(ICombatant caster, string skillId);
}

public class SkillResult
{
    public string SkillId { get; set; }                                // D-T11 [X42 fixed]
    public float DamageDealt { get; set; }
    public List<ICombatant> AffectedTargets { get; set; }
    public List<StatusEffect> AppliedEffects { get; set; }
    public bool Success { get; set; }
    public string FailureReason { get; set; }
}
```

### 4.4 Item Interfaces

#### IItem

```csharp
public interface IItem : IGameEntity
{
    // Item properties
    string Name { get; }
    Rarity Rarity { get; }
    string BaseTypeId { get; }
    ItemSlot Slot { get; set; }
    
    // Stats
    IStatCollection Stats { get; }
    
    // Requirements
    int RequiredLevel { get; set; }
    int RequiredStrength { get; set; }
    int RequiredDexterity { get; set; }
    int RequiredIntelligence { get; set; }
    
    // Events
    event Action<IItem, ICombatant> OnEquip;
    event Action<IItem, ICombatant> OnUnequip;
    
    // Validation
    bool CanEquip(ICombatant character);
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
                                        │  Deserialized │
                                        │  Content     │
                                        └──────────────┘
                                               │
                                               ▼
                                        ┌──────────────┐
                                        │   Gameplay    │
                                        │   Systems     │
                                        └──────────────┘
```

### 5.2 Runtime Content Access

```
┌─────────────────────────────────────────────────────────┐
│                    Runtime Access Pattern                │
├─────────────────────────────────────────────────────────┤
│                                                          │
│  ContentLoader ──▶ ContentCache ──▶ GameplaySystems    │
│       │               │                  │              │
│       │               ▼                  │              │
│       │         ContentRegistry ────────┘              │
│       │                                                │
│       └────────── Schema Version Check ────────────────┘
│                                                          │
└─────────────────────────────────────────────────────────┘
```

### 5.3 Combat Calculation Flow

```
1. Skill Execution Request
   │
   ▼
2. Load Skill Data + Support Data
   │
   ▼
3. Validate Compatibility (tags, requirements)
   │
   ▼
4. Apply Support Modifiers to stats
   │
   ▼
5. Calculate Base Damage
   │
   ▼
6. Apply Increased/Reduced Modifiers
   │
   ▼
7. Calculate Resistance (defender)
   │
   ▼
8. Apply Penetration (attacker)
   │
   ▼
9. Apply Critical Multiplier
   │
   ▼
10. Final Damage
    │
    ▼
11. Trigger Events (OnHit, OnCritical, etc.)
    │
    ▼
12. Execute Trigger Procs
```

---

## 6. THREAD MODEL

### 6.1 Main-Thread Combat Core

**Design Decision (D-T01):** The combat core runs **synchronously on the game main
thread** — worker threads are used only for content load/validation, never for combat.

```
┌─────────────────────────────────────────────────────────┐
│                    Thread Model                          │
├─────────────────────────────────────────────────────────┤
│  Godot Main Thread                                       │
│  │  ┌─────────────────────────────────────────┐        │
│  │  │  Game Loop (60 FPS)                      │        │
│  │  │  ┌─────────┐  ┌──────────────┐  ┌──────┐ │        │
│  │  │  │  Input   │→│ Combat Tick   │→│Render│ │        │
│  │  │  └─────────┘  │  DoT / Events │  └──────┘ │        │
│  │  │               │  Damage calc  │           │        │
│  │  │               │  AI intents   │           │        │
│  │  │               └──────────────┘           │        │
│  │  └─────────────────────────────────────────┘        │
│  │                                                      │
│  Worker Threads (content only)                          │
│  │  JSON parse → schema validate → registry swap        │
│  │  (applied at next safe point, 18 §5.2)               │
│  └─────────────────────────────────────────────────────┘
└─────────────────────────────────────────────────────────┘
```

> **[X17 fixed]** the previous diagram ran a "Combat Thread (Worker)" — that contradicts
> D-T01/D-T02 (sync combat, no `async` in the core) and required snapshot/interpolation.

### 6.2 Synchronization

**Thread safety:**
- Combat core: **no locks** — single-threaded by construction.
- Content loader runs on a worker; it publishes an **immutable registry snapshot** that
  the main thread swaps in at a safe point (never mid-tick, `18` §5.2).
- Render reads authoritative combat positions once per frame; no lock-free queues needed
  inside combat.

**Example:**
```csharp
// Plain queue — combat is single-threaded, no locks required (D-T01)
public class CombatEventQueue
{
    private readonly Queue<CombatEvent> _queue = new();
    
    public void Enqueue(CombatEvent @event) => _queue.Enqueue(@event);
    
    public CombatEvent Dequeue() => _queue.Dequeue();
    
    public int Count => _queue.Count;
}
```

---

## 7. MEMORY MANAGEMENT

### 7.1 Entity Pooling

```csharp
public class EntityPool<T> where T : IGameEntity, new()
{
    private readonly Stack<T> _pool = new();
    private readonly int _initialSize = 500;
    
    public EntityPool()
    {
        for (int i = 0; i < _initialSize; i++)
        {
            _pool.Push(PoolRent());
        }
    }
    
    public T Rent()
    {
        return _pool.Count > 0 ? _pool.Pop() : new T();
    }
    
    public void Return(T entity)
    {
        Reset(entity);
        _pool.Push(entity);
    }
    
    private void Reset(T entity)
    {
        entity.Initialize();
        entity.IsAlive = false;
        // Reset components
    }
}
```

### 7.2 DoT Cleanup

```csharp
public class DoTManager
{
    private const int MaxStacksPerTarget = 20;                         // D-C13 [X41 fixed]
    private const int MaxTotalDoTs = 100;
    private readonly Dictionary<Guid, List<DoTInstance>> _activeDoTs = new();
    private readonly List<DoTInstance> _toRemove = new();

    public void Tick(float deltaTime)
    {
        // Find expired DoTs — game clock only (D-T03) [X16 fixed]
        var now = _gameClock.Seconds;
        foreach (var kvp in _activeDoTs)
        {
            var list = kvp.Value;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (now - list[i].AppliedAt > list[i].Duration)
                {
                    list.RemoveAt(i);
                }
            }
        }
    }
}
```

### 7.3 Weak References for Long-Running Effects

```csharp
public class LongRunningEffect
{
    private readonly WeakReference _target;
    
    public LongRunningEffect(IGameEntity target)
    {
        _target = new WeakReference(target);
    }
    
    public bool IsTargetAlive()
    {
        return _target.IsAlive;
    }
}
```

---

## 8. ERROR HANDLING

### 8.1 Content Validation Errors

```csharp
public class ContentValidationException : Exception
{
    public string FileName { get; }
    public string ErrorPath { get; }
    public string ErrorMessage { get; }
    
    public ContentValidationException(
        string fileName,
        string errorPath,
        string errorMessage)
        : base($"{fileName}: {errorPath} - {errorMessage}")
    {
        FileName = fileName;
        ErrorPath = errorPath;
        ErrorMessage = errorMessage;
    }
}
```

### 8.2 Runtime Errors

```csharp
public class CombatException : Exception
{
    public Guid CombatantId { get; }
    public string CombatantName { get; }
    public string ErrorType { get; }
    
    public CombatException(
        string message,
        Guid combatantId,
        string combatantName,
        string errorType)
        : base(message)
    {
        CombatantId = combatantId;
        CombatantName = combatantName;
        ErrorType = errorType;
    }
}
```

---

## 9. PERFORMANCE METRICS

### 9.1 Key Metrics

| Metric | Target | Measurement Point |
|--------|--------|-------------------|
| Combat Tick Duration | < 1ms | Per tick |
| Entity Creation/Release | < 0.1ms | Pool operations |
| DoT Tick Count | < 100 | Stress test |
| Memory per Entity | < 1KB | Profiler |
| GC Allocations per Tick | 0 | Stress test |

### 9.2 Profiling Points

- Combat tick loop
- DoT processing
- Event invocation
- Entity pooling
- Content loading

---

## APPENDIX A: CONFIGURATION

### 9.1 Runtime Configuration

```json
{
  "schemaVersion": "1.0.0",
  "runtimeConfig": {
    "maxEntities": 1000,
    "maxDoTPerTarget": 20,
    "maxDoTsTotal": 100,
    "maxEventBudget": 1000,
    "maxRecursionDepth": 10,
    "combatTickRate": 60,
    "entityPoolSize": 500
  },
  "debug": {
    "logCombatCalculations": false,
    "logDoTEvents": false,
    "logTriggerProcs": false
  }
}
```

---

*Document maintained by development team. Last updated: 2026-01-01*
