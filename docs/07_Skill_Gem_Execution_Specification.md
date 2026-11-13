# SKILL GEM EXECUTION SPECIFICATION
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Overview](#1-overview)
2. [Skill Gem System](#2-skill-gem-system)
3. [Active Skills](#3-active-skills)
4. [Support Gems](#4-support-gems)
5. [Skill Composition](#5-skill-composition)
6. [Execution Graph](#6-execution-graph)
7. [Targeting & Delivery](#7-targeting--delivery)
8. [Resource & Cooldown Management](#8-resource--cooldown-management)
9. [Trigger/Proc System](#9-triggerproc-system)
10. [Example Execution Flow](#10-example-execution-flow)

---

## 1. OVERVIEW

This document specifies the skill gem execution system, including how active and support gems work together to create composite skills. The system is designed to be data-driven, allowing content creators to define skill interactions without code changes.

---

## 2. SKILL GEM SYSTEM

### 2.1 Gem Types

| Gem Type | ID Format | Description |
|----------|-----------|-------------|
| Active Gem | SKL### | Primary skill that executes |
| Support Gem | SUP### | Modifies active skill behavior |

> **In-world:** both gem types are **fallglass** — shards and lenses (canon:
> `21_Narrative_Bible.md` §2.5). Tag compatibility (§3.2) is the fiction's physics,
> not an arbitrary rule.

### 2.2 Gem Relationship

```
Active Gem (Parent)
├── Support Gem 1 (Child)
├── Support Gem 2 (Child)
└── Support Gem 3 (Child)
```

**Rule:** An active skill can have 0+ support gems linked.

---

## 3. ACTIVE SKILLS

### 3.1 Active Skill Structure

```
Active Skill
├── ID (e.g., SKL001)
├── Name
├── Tags (Fire, Cold, Lightning, etc.)
├── Base Damage
├── Damage Type
├── Resource Cost
├── Cooldown
├── Targeting Type
├── Effects
└── Supported Modifier Categories
```

### 3.2 Skill Tags

Skills have tags that determine:
- **Filtering:** Which supports can apply
- **Compatibility:** Which supports are compatible
- **Damage Type:** Fire, Cold, Lightning, etc.

**Allowed Tags:**
- Element: Fire, Cold, Lightning, Acid, Chaos, Physical
- Target: Single Target, Area, Projectile, AoE
- Effect: DoT, Stun, Slow, Freeze, Summon
- Type: Attack, Spell

### 3.3 Example Active Skill

```json
{
  "id": "SKL001",
  "name": "Fireball",
  "tags": ["Fire", "Single Target", "Projectile"],
  "baseDamage": 50,
  "damageType": "Fire",
  "resourceCost": 10,
  "cooldown": 2.0,
  "targeting": "SingleTarget",
  "effects": [
    {
      "type": "DoT",
      "value": 10,
      "duration": 5.0
    }
  ]
}
```

---

## 4. SUPPORT GEMS

### 4.1 Support Gem Structure

```
Support Gem
├── ID (e.g., SUP001)
├── Name
├── Required Tags (must match active skill)
├── Excluded Tags (prevents application)
├── Modifiers (applied when linked)
└── Execution Behavior (when to apply)
```

### 4.2 Tag Compatibility Rules

**Required Tags:** All required tags must match the active skill's tags.

**Excluded Tags:** If the active skill has any excluded tags, the support cannot apply.

**Example:**

```json
{
  "id": "SUP002",
  "name": "Increased Fire Damage",
  "requiredTags": ["Fire"],
  "excludedTags": [],
  "modifiers": [
    {
      "id": "MOD_SUP002_001",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "appliesTo": "Fire",
      "value": 0.5
    }
  ]
}
```

**Application:** This support applies to Fire skills (has "Fire" tag) and does not exclude any tags.

### 4.3 Support Modifier Types

| Modifier Type | Description | Example |
|---------------|-------------|---------|
| DamageMultiplier | Scales damage (use `mode` for how it combines) | "50% increased Fire Damage" (mode=Increased) |
| DamageAdded | Adds flat damage | +20 Fire Damage (mode=Added) |
| FireResistance (etc.) | Changes resistance | +10% Fire Resistance (mode=Added) |
| CriticalMultiplier | Scales crit damage | +25% Critical Multiplier |
| CriticalChance | Scales crit chance | +5% Critical Chance |
| ResourceCost | Reduces resource cost | -10% Mana Cost (mode=Reduced) |
| CooldownReduction | Reduces cooldown | -15% Cooldown (mode=Reduced) |
| DamageOverTime | Additive "increased DoT" group (D-C20) | +20% increased Damage over Time |
| DamageOverTimeMultiplier | Per-type DoT multiplier, Σ clamp +100% (D-C19) | +30% Fire DoT Multiplier |

> **[X11] fixed:** `Increased`/`Reduced` are **modes** (D-C03), not modifier types.
> `mode: More` = "20% more Damage" (multiplies individually);
> `mode: Increased` = sums into the additive group.

### 4.4 Example Support Gems

```json
// Increased Damage
{
  "id": "SUP001",
  "name": "Increased Damage",
  "requiredTags": ["All"],
  "excludedTags": [],
  "modifiers": [
    {
      "id": "MOD_SUP001_001",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "value": 0.2
    }
  ]
}

// Element-Specific Damage
{
  "id": "SUP002",
  "name": "Increased Fire Damage",
  "requiredTags": ["Fire"],
  "excludedTags": [],
  "modifiers": [
    {
      "id": "MOD_SUP002_001",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "appliesTo": "Fire",
      "value": 0.5
    }
  ]
}

// Critical Chance
{
  "id": "SUP008",
  "name": "Critical Chance",
  "requiredTags": ["All"],
  "excludedTags": [],
  "modifiers": [
    {
      "id": "MOD_SUP008_001",
      "type": "CriticalChance",
      "mode": "Increased",
      "value": 0.05
    }
  ]
}
```

---

## 5. SKILL COMPOSITION

### 5.1 Composition Rules

**Rule 1:** Support gems must match active skill tags.

**Rule 2:** Support gems are applied in order (by priority or insertion order).

**Rule 3:** Modifiers from all supports are combined and applied.

### 5.2 Composition Example

```
Active Skill: Fireball (SKL001)
  Tags: [Fire, Single Target, Projectile]

Linked Supports:
  1. Increased Damage (SUP001)
     - Required: [All] ✓
     - Excluded: [] ✓
     - Modifiers: [+20% Damage]
  
  2. Increased Fire Damage (SUP002)
     - Required: [Fire] ✓
     - Excluded: [] ✓
     - Modifiers: [+50% Fire Damage]
  
  3. Critical Chance (SUP008)
     - Required: [All] ✓
     - Excluded: [] ✓
     - Modifiers: [+5% Critical Chance]

Resulting Skill:
  Base: Fireball
  Modifiers Applied:
    - +20% Damage
    - +50% Fire Damage
    - +5% Critical Chance
```

### 5.3 Compatibility Check Algorithm

```csharp
public bool CheckCompatibility(
    SkillData activeSkill,
    SupportData supportData)
{
    // Check required tags — ["All"] is a wildcard (D-T08, fixed X12)
    foreach (var requiredTag in supportData.RequiredTags)
    {
        if (requiredTag == "All") continue;              // wildcard matches any skill
        if (!activeSkill.Tags.Contains(requiredTag))
        {
            return false;
        }
    }
    
    // Check excluded tags
    foreach (var excludedTag in supportData.ExcludedTags)
    {
        if (excludedTag == "All") continue;              // excluding "All" = supports nothing; treat as no-op
        if (activeSkill.Tags.Contains(excludedTag))
        {
            return false;
        }
    }
    
    return true;
}
```

---

## 6. EXECUTION GRAPH

### 6.1 Execution Flow

```
┌─────────────────────────────────────────────────────────────┐
│                    SKILL EXECUTION GRAPH                     │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  1.  Skill Cast Request                                      │
│     │                                                        │
│     ▼                                                        │
│  2.  Check Resource Availability                             │
│     │                                                        │
│     ▼                                                        │
│  3.  Check Cooldown                                         │
│     │                                                        │
│     ▼                                                        │
│  4.  Load Skill Data + Support Data                         │
│     │                                                        │
│     ▼                                                        │
│  5.  Validate Compatibility                                  │
│     │                                                        │
│     ▼                                                        │
│  6.  Apply Support Modifiers to Stats                       │
│     │                                                        │
│     ▼                                                        │
│  7.  Execute Skill (cast projectile, apply effects)         │
│     │                                                        │
│     ▼                                                        │
│  8.  Handle Targeting (find targets, calculate AoE)         │
│     │                                                        │
│     ▼                                                        │
│  9.  Calculate Damage                                       │
│     │                                                        │
│     ▼                                                        │
│ 10.  Apply Damage to Targets                                 │
│     │                                                        │
│     ▼                                                        │
│ 11.  Trigger OnHit Events                                    │
│     │                                                        │
│     ▼                                                        │
│ 12.  Trigger OnCritical Events (if applicable)              │
│     │                                                        │
│     ▼                                                        │
│ 13.  Apply DoT Effects                                       │
│     │                                                        │
│     ▼                                                        │
│ 14.  Start Cooldown                                          │
│     │                                                        │
│     ▼                                                        │
│ 15.  Return SkillResult                                      │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 6.2 Execution State Machine

```
┌─────────────────────────────────────────────────────────────┐
│                    SKILL STATE MACHINE                       │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  READY ──[Cast]──▶ CHARGING ──[Cast Complete]──▶ EXECUTING │
│    │                   │                              │      │
│    │                  └──────[Cancel]────────────────┘      │
│    │                                                          │
│    └──────────[Cooldown]───────────────────────────────────┘ │
│                                                               │
│  EXECUTING ──[Complete]──▶ COOLDOWN ──[Cooldown Expired]──▶ READY
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

---

## 7. TARGETING & DELIVERY

### 7.1 Targeting Types

| Type | Description | Target Selection |
|------|-------------|------------------|
| Single Target | Hits one enemy | Closest, furthest, random |
| Area | Hits all in radius | All enemies within AoE |
| Projectile | Travels to target | Single target, travels |
| AoE Circle | Circular area damage | All in circle |
| Line | Linear area damage | All in line path |
| Cone | Conical area damage | All in cone area |

### 7.2 Target Selection Rules

**Single Target:**
- Closest: Sort by distance, pick first
- Furthest: Sort by distance, pick last
- Random: Random selection

**Area Damage:**
- Calculate distance from skill origin
- Include all targets within AoE radius
- Apply damage to all included targets

### 7.3 Example Targeting

```csharp
public List<ICombatant> GetTargets(
    ICombatant caster,
    ICombatant primaryTarget,
    float areaRadius)
{
    var targets = new List<ICombatant>();
    
    // Add primary target
    targets.Add(primaryTarget);
    
    // Find additional targets in AoE
    foreach (var enemy in World.GetNearbyEnemies(caster.Position, areaRadius))
    {
        if (enemy != primaryTarget && !targets.Contains(enemy))
        {
            targets.Add(enemy);
        }
    }
    
    return targets;
}
```

---

## 8. RESOURCE & COOLDOWN MANAGEMENT

### 8.1 Resource Types

| Type | Symbol | Max Value | Source |
|------|--------|-----------|--------|
| Mana | ⚡ | Configurable | Equipment, passives |
| Energy | 🔋 | 100 | Equipment, passives |
| Life | ❤️ | Configurable | Equipment, passives |

### 8.2 Resource Cost Calculation

```
Effective Cost = Base Cost × (1 - ResourceCostReduction)
```

**Example:**
- Base Cost: 10 Mana
- Mana Cost Reduction: 20%
- Effective Cost: 10 × (1 - 0.20) = 8 Mana

### 8.3 Cooldown Management

```csharp
public class CooldownManager
{
    // Game clock only (D-T03) — never DateTime.UtcNow [X16 fixed]
    private readonly Dictionary<string, double> _cooldownEnds = new();
    
    public bool CanCast(string skillId, double now)
    {
        if (!_cooldownEnds.TryGetValue(skillId, out var cooldownEnd))
        {
            return true;
        }
        
        return now >= cooldownEnd;
    }
    
    public void ApplyCooldown(string skillId, float durationSeconds, double now)
    {
        _cooldownEnds[skillId] = now + durationSeconds;
    }
    
    public float GetCooldownRemaining(string skillId, double now)
    {
        if (!_cooldownEnds.TryGetValue(skillId, out var cooldownEnd))
        {
            return 0;
        }
        
        if (now >= cooldownEnd)
        {
            return 0;
        }
        
        return (float)(cooldownEnd - now);
    }
}
```

### 8.4 Cooldown Reduction

```
Effective Cooldown = Base Cooldown × (1 - CooldownReduction)

Example:
- Base Cooldown: 2.0s
- Cooldown Reduction: 30%
- Effective Cooldown: 2.0 × (1 - 0.30) = 1.4s
```

---

## 9. TRIGGER/PROC SYSTEM

### 9.1 Trigger Types

| Trigger | Description | Example |
|---------|-------------|---------|
| OnHit | Activated on successful hit | "On Hit: Apply Poison" |
| OnCritical | Activated on critical hit | "On Critical: Heal 10%" |
| OnKill | Activated on enemy death | "On Kill: Gain 5 Energy" |
| OnDamageTaken | Activated when enemy takes damage | "On Damage Taken: Apply Bleed" |
| OnStart | Activated when effect starts | "On Start: Gain 100% More Damage" |
| OnEnd | Activated when effect ends | "On End: Gain 50 Energy" |

### 9.2 Trigger Definition

```json
{
  "id": "TRG_SKL001_001",
  "triggerType": "OnHit",
  "effects": [
    {
      "type": "DoT",
      "value": 15,
      "duration": 5.0,
      "doTType": "Poison"
    }
  ]
}
```

### 9.3 Trigger Execution Order

**Order per hit:**

```
1. OnHit triggers
2. OnCritical triggers (if critical)
3. OnKill triggers (if enemy died)
4. OnDamageTaken triggers (if applicable)
```

### 9.4 Trigger Example

```csharp
public class TriggerSystem
{
    private readonly Dictionary<string, List<TriggerEffect>> _triggers = new();
    
    public void OnHit(ICombatant attacker, ICombatant defender, float damage)
    {
        var triggers = GetTriggers(attacker, "OnHit");
        
        foreach (var trigger in triggers)
        {
            ApplyEffects(defender, trigger.Effects);
        }
    }
    
    public void OnCritical(ICombatant attacker, ICombatant defender, float damage)
    {
        var triggers = GetTriggers(attacker, "OnCritical");
        
        foreach (var trigger in triggers)
        {
            ApplyEffects(defender, trigger.Effects);
        }
    }
    
    public void OnKill(ICombatant killer, ICombatant victim)
    {
        var triggers = GetTriggers(killer, "OnKill");
        
        foreach (var trigger in triggers)
        {
            ApplyEffects(victim, trigger.Effects);
        }
    }
}
```

---

## 10. EXAMPLE EXECUTION FLOW

### 10.1 Complete Execution Example

```
Scenario:
- Character casts Fireball (SKL001)
- Linked supports: Increased Damage (SUP001), Increased Fire Damage (SUP002)
- Target: Goblin with +25% Fire Resistance
- Character has: 10% Critical Chance, 2.5x Critical Multiplier

Execution:

1. Cast Request
   - Character requests to cast SKL001

2. Resource Check
   - Mana: 200/200
   - Cost: 10 Mana ✓

3. Cooldown Check
   - SKL001 cooldown: 0s ✓

4. Load Data
   - Active: Fireball (base 50 Fire, 10 DoT)
   - Support 1: +20% Damage
   - Support 2: +50% Fire Damage

5. Compatibility Check
   - Fireball has [Fire] tag
   - SUP001 requires [All] ✓
   - SUP002 requires [Fire] ✓

6. Apply Modifiers (D-C03: Increased/Reduced SUM into one group)
   - Base Damage: 50
   - ΣIncreased = +20% (SUP001) + 50% (SUP002) = +70%   [X13 fixed: was ×1.2×1.5]
   - After modifiers: 50 × 1.70 = 85
   - DoT: 10 (unchanged; DoT formula per 11 §6.2)

7. Execute Skill
   - Fireball projectile travels to target
   - Hits Goblin

8. Calculate Damage
   - Base: 85 Fire
   - Resistance: +25% Fire
   - Damage Taken: 85 × (100/125) = 68

9. Critical Check
   - Roll: 12 (less than 10%? No)
   - Not critical

10. Apply Damage
    - Goblin takes 68 Fire Damage
    - Goblin Health: 100 → 32

11. Trigger OnHit
    - Trigger: "On Hit: Apply Poison"
    - Apply Poison DoT: base 25% × 68 snapshot = 17 DPS over 5s (11 §6.2)

12. Start Cooldown
    - SKL001 cooldown: 2.0s

13. Return Result
    - Damage: 68
    - Affected: [Goblin]
    - Success: true
```

### 10.2 Skill Result Structure

```csharp
public class SkillResult
{
    public Guid SkillId { get; set; }
    public string SkillName { get; set; }
    public float DamageDealt { get; set; }
    public List<ICombatant> AffectedTargets { get; set; }
    public List<StatusEffect> AppliedEffects { get; set; }
    public bool Success { get; set; }
    public string FailureReason { get; set; }
    public float ResourceCost { get; set; }
    public float CooldownRemaining { get; set; }
}
```

---

## 11. SPECIAL MECHANICS

### 11.1 Multihit Skills

Some skills hit multiple times:

```json
{
  "id": "SKL003",
  "name": "Lightning Bolt",
  "tags": ["Lightning", "Single Target", "Projectile"],
  "baseDamage": 40,
  "multihitCount": 3,
  "multihitInterval": 0.3
}
```

### 11.2 Summoned Skills

Some skills create summoned entities:

```json
{
  "id": "SKL010",
  "name": "Energy Vortex",
  "tags": ["Chaos", "Summon"],
  "baseDamage": 0,
  "summonId": "SUM_VORTEX",
  "summonDuration": 30.0
}
```

### 11.3 Area Damage Skills

```json
{
  "id": "SKL005",
  "name": "Emberfall",
  "tags": ["Fire", "Area", "DoT"],
  "baseDamage": 20,
  "targeting": "AoECircle",
  "areaOfEffect": 3.0,
  "effects": [
    { "kind": "Damage", "damageType": "Fire", "target": "Area" },
    { "kind": "ApplyStatus", "statusId": "STE_BURN_01", "target": "Area" }
  ]
}
```

> **[X14] fixed:** `areaRadius`/`doTDamage`/`doTDuration` are not schema fields —
> DoT lives in a `StatusEffect` (`18` §3.2) referenced via `effects[]`.

---

## 12. PERFORMANCE CONSIDERATIONS

### 12.1 Optimization Strategies

1. **Cache loaded skill data** to avoid repeated JSON parsing
2. **Pre-calculate compatibility** at load time
3. **Use object pooling** for skill effects
4. **Batch AoE damage** calculations
5. **Limit trigger depth** to prevent stack overflow

### 12.2 Skill Cache

```csharp
public class SkillCache
{
    private readonly Dictionary<string, SkillData> _cache = new();
    
    public SkillData GetSkill(string skillId)
    {
        if (_cache.TryGetValue(skillId, out var skill))
        {
            return skill;
        }
        
        // Load from content
        var loaded = LoadSkill(skillId);
        _cache[skillId] = loaded;
        return loaded;
    }
    
    public void Clear()
    {
        _cache.Clear();
    }
}
```

---

## APPENDIX A: SUPPORT REFERENCE

### A.1 All Available Supports

| ID | Name | Required Tags | Effect |
|----|------|---------------|--------|
| SUP001 | Increased Damage | All | +20% Damage |
| SUP002 | Fire Damage | Fire | +50% Fire Damage |
| SUP003 | Cold Damage | Cold | +50% Cold Damage |
| SUP004 | Lightning Damage | Lightning | +50% Lightning Damage |
| SUP005 | Acid Damage | Acid | +50% Acid Damage |
| SUP006 | Chaos Damage | Chaos | +50% Chaos Damage |
| SUP007 | Critical Multiplier | All | +25% Critical Multiplier |
| SUP008 | Critical Chance | All | +5% Critical Chance |
| SUP009 | Cooldown Reduction | All | -10% Cooldown |
| SUP010 | Reduced Resource Cost | All | -10% Resource Cost |
| SUP011 | Increased AoE | Area | +30% Area of Effect |
| SUP012 | Reduced Enemy Resistance | All | -10% Enemy Resistance |

---

*Document maintained by development team. Last updated: 2026-01-01*
