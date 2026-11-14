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
  "tags": ["Fire", "Spell", "Single Target", "Projectile"],
  "baseDamage": 50,
  "weaponDamageMultiplier": 0.0,
  "damageType": "Fire",
  "resourceCost": 10,
  "resourceType": "Mana",
  "cooldown": 2.0,
  "castTime": 0.5,
  "targeting": "Projectile",
  "projectileSpeed": 18.0,
  "effects": [
    {
      "kind": "ApplyStatus",
      "statusId": "STE001",
      "target": "EventTarget",
      "durationSeconds": 5.0
    }
  ],
  "supportedModifiers": [
    "Damage",
    "ResourceCost",
    "Cooldown",
    "SpellSpeed"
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
│  READY ──[Cast]──▶ CHARGING ──[Cast Point]──▶ EXECUTING     │
│    ▲                   │                        │            │
│    │             [Stun/Freeze]              [Complete]       │
│    │                   ▼                        ▼            │
│    │              INTERRUPTED ─────────┐     COOLDOWN        │
│    │              (no cost/CD)         │        │            │
│    └───────────────────────────────────┴──[CD Expired]       │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

**Cast & Interrupt Rules (`D-T10`):**
- While `CHARGING` (`castTime > 0`), player movement is locked (`velocity = 0`).
- **Commit Point:** Mana/Energy cost and Cooldown begin **only when transitioning from `CHARGING → EXECUTING`** (instant-cast skills with `castTime = 0` commit immediately).
- If interrupted by **Stun** or **Freeze** during `CHARGING`, transition to `INTERRUPTED → READY`: **zero Mana spent, zero Cooldown started**, and no projectiles/effects are spawned.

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
  "id": "TRG001",
  "ownerSkillId": "SKL001",
  "event": "OnHit",
  "chancePercent": 100.0,
  "internalCooldownSeconds": 0.0,
  "maxTriggersPerSecond": 20,
  "effects": [
    {
      "kind": "ApplyStatus",
      "statusId": "STE002",
      "target": "EventTarget",
      "durationSeconds": 5.0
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
- Target: Hollow Thrall (`MON001`) with +25% Fire Resistance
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
   - Active: Fireball (base 50 Fire)
   - Support 1: +20% Damage
   - Support 2: +50% Fire Damage

5. Compatibility Check
   - Fireball has [Fire] tag
   - SUP001 requires [All] ✓
   - SUP002 requires [Fire] ✓

6. Apply Modifiers (D-C03: Increased/Reduced SUM into one group)
   - Base Damage (pre-modifier): 50
   - ΣIncreased = +20% (SUP001) + 50% (SUP002) = +70%   [X13 fixed: was ×1.2×1.5]
   - Hit damage after modifiers: 50 × 1.70 = 85

7. Execute Skill
   - Fireball projectile travels to target (18 m/s)
   - Hits Hollow Thrall

8. Calculate Damage
   - Post-modifier Fire: 85
   - Resistance: +25% Fire
   - Damage Taken: 85 × (100/125) = 68

9. Critical Check
   - Roll: 12 (less than 10%? No)
   - Not critical

10. Apply Damage
    - Hollow Thrall takes 68 Fire Damage
    - Remaining Health: 60 → 0 (or if Elite 240 → 172)

11. Trigger OnHit (no double-dip, D-C19 [X38])
    - Trigger: "On Hit: Apply Poison"
    - Poison base = 25% × pre-modifier base (50) = 12.5 DPS × (1 + ΣInc_Poison/Chaos) × 100/(100+ChaosRes)

12. Start Cooldown
    - SKL001 cooldown: 2.0s

13. Return Result
    - Damage: 68
    - Affected: [MON001]
    - Success: true
```

### 10.2 Skill Result Structure

```csharp
public class SkillResult
{
    public string SkillId { get; set; }                                // ContentId [D-T11, X42]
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
  "tags": ["Lightning", "Spell", "Single Target", "Projectile"],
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
  "tags": ["Chaos", "Spell", "Summon"],
  "baseDamage": 0,
  "summonId": "MON005",
  "summonDuration": 30.0
}
```

### 11.3 Area Damage Skills

```json
{
  "id": "SKL005",
  "name": "Emberfall",
  "tags": ["Fire", "Spell", "Area", "DoT"],
  "baseDamage": 20,
  "targeting": "AoECircle",
  "areaOfEffect": 3.0,
  "effects": [
    { "kind": "Damage", "damageType": "Fire", "target": "Area", "amount": 20 },
    { "kind": "ApplyStatus", "statusId": "STE001", "target": "Area", "durationSeconds": 4.0 }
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

## APPENDIX A: CANONICAL SKILL, SUPPORT & STATUS EFFECT CATALOGS

### A.1 Active Skills Catalog (`SKL001–SKL010`)

All 10 vertical slice active skills validate against `05` §3.1 `SkillData.json` and align with
`01` §5.2, `07` §11, `08` App. A.1, and `[D-C22]` (dual Spell/Attack coverage across ranged,
AoE, DoT, summon, and weapon-scaled strike kits).

| ID | Name | Tags | DamageType | BaseDamage | WeaponMult | Cost (`Mana`) | Cooldown (s) | CastTime (s) | Targeting (`05` §3.1) | Geometry / Special Fields | Effects (`kind` / `target` / payload) | SupportedModifiers |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `SKL001` | **Fireball** | `["Fire", "Spell", "Single Target", "Projectile"]` | `Fire` | `50` | `0.0` | `10` | `2.0` | `0.5` | `Projectile` | `projectileSpeed: 18.0`, `projectileCount: 1` | `ApplyStatus(STE001, EventTarget, 5.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL002` | **Ice Nova** | `["Cold", "Spell", "Area"]` | `Cold` | `40` | `0.0` | `15` | `3.0` | `0.4` | `Area` | `areaOfEffect: 4.5` | `ApplyStatus(STE005, Area, 3.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL003` | **Lightning Bolt** | `["Lightning", "Spell", "Single Target", "Projectile"]` | `Lightning` | `40` | `0.0` | `12` | `1.5` | `0.3` | `Projectile` | `projectileSpeed: 22.0`, `multihitCount: 3`, `multihitInterval: 0.3` | `ApplyStatus(STE006, EventTarget, 4.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL004` | **Poison Cloud** | `["Chaos", "Spell", "Area", "DoT"]` | `Chaos` | `15` | `0.0` | `18` | `4.0` | `0.5` | `AoECircle` | `areaOfEffect: 4.0` | `ApplyStatus(STE002, Area, 5.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL005` | **Emberfall** | `["Fire", "Spell", "Area", "DoT"]` | `Fire` | `20` | `0.0` | `22` | `5.0` | `0.6` | `AoECircle` | `areaOfEffect: 3.0` | `Damage(Fire, Area, 20)` + `ApplyStatus(STE001, Area, 5.0s)` + `ApplyStatus(STE003, Area, 6.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL006` | **Arcane Lash** | `["Lightning", "Attack", "Spell", "Single Target"]` | `Lightning` | `30` | `1.25` | `8` | `1.0` | `0.2` | `SingleTarget` | `areaOfEffect: 2.5` (strike reach) | `ApplyStatus(STE006, EventTarget, 4.0s)` | `["Damage", "ResourceCost", "Cooldown", "AttackSpeed", "SpellSpeed"]` |
| `SKL007` | **Cold Snap** | `["Cold", "Spell", "Single Target"]` | `Cold` | `65` | `0.0` | `16` | `4.0` | `0.4` | `SingleTarget` | `areaOfEffect: 1.0` | `ApplyStatus(STE005, EventTarget, 3.0s)` + `ApplyStatus(STE007, EventTarget, 2.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL008` | **Acid Spray** | `["Acid", "Attack", "Area", "DoT"]` | `Acid` | `25` | `1.10` | `14` | `2.5` | `0.3` | `Cone` | `areaOfEffect: 6.0`, `coneAngleDegrees: 60.0` | `ApplyStatus(STE002, Area, 5.0s)` + `ApplyStatus(STE004, Area, 8.0s)` | `["Damage", "ResourceCost", "Cooldown", "AttackSpeed"]` |
| `SKL009` | **Chaos Wave** | `["Chaos", "Spell", "Area"]` | `Chaos` | `75` | `0.0` | `24` | `5.0` | `0.6` | `Line` | `areaOfEffect: 8.0`, `lineWidth: 2.0` | `ApplyStatus(STE008, Area, 5.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |
| `SKL010` | **Energy Vortex** | `["Chaos", "Spell", "Area", "Summon"]` | `Chaos` | `0` | `0.0` | `30` | `10.0` | `0.8` | `AoECircle` | `areaOfEffect: 4.0`, `summonId: "MON005"`, `summonDuration: 30.0` | `Summon(MON005, Area, 30.0s)` | `["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]` |

### A.2 Support Gems Catalog (`SUP001–SUP012`)

All 12 slice supports validate against `05` §4.1 `SupportData.json`, use `[D-N02]` display names,
`["All"]` wildcard per `[D-T08]`, and strictly reference the 29-value `ModifierType` enum (`05` §8.1).

| ID | Name (`D-N02`) | RequiredTags | ExcludedTags | ModifierType (`05` §8.1) | Mode (`D-C03`) | AppliesTo | Value | ExecutionBehavior |
|---|---|---|---|---|---|---|---|---|
| `SUP001` | **Increased Damage** | `["All"]` | `[]` | `DamageMultiplier` | `Increased` | `"All"` | `0.20` | `OnCast` |
| `SUP002` | **Increased Fire Damage** | `["Fire"]` | `[]` | `DamageMultiplier` | `Increased` | `"Fire"` | `0.50` | `OnCast` |
| `SUP003` | **Increased Cold Damage** | `["Cold"]` | `[]` | `DamageMultiplier` | `Increased` | `"Cold"` | `0.50` | `OnCast` |
| `SUP004` | **Increased Lightning Damage** | `["Lightning"]` | `[]` | `DamageMultiplier` | `Increased` | `"Lightning"` | `0.50` | `OnCast` |
| `SUP005` | **Increased Acid Damage** | `["Acid"]` | `[]` | `DamageMultiplier` | `Increased` | `"Acid"` | `0.50` | `OnCast` |
| `SUP006` | **Increased Chaos Damage** | `["Chaos"]` | `[]` | `DamageMultiplier` | `Increased` | `"Chaos"` | `0.50` | `OnCast` |
| `SUP007` | **Critical Multiplier** | `["All"]` | `["Summon"]` | `CriticalMultiplier` | `Added` | `"All"` | `0.25` | `OnCast` |
| `SUP008` | **Critical Chance** | `["All"]` | `["Summon"]` | `CriticalChance` | `Increased` | `"All"` | `0.05` | `OnCast` |
| `SUP009` | **Cooldown Reduction** | `["All"]` | `[]` | `CooldownReduction` | `Reduced` | `"All"` | `0.10` | `OnCast` |
| `SUP010` | **Reduced Resource Cost** | `["All"]` | `[]` | `ResourceCost` | `Reduced` | `"All"` | `0.10` | `OnCast` |
| `SUP011` | **Increased Area of Effect** | `["Area"]` | `[]` | `DamageMultiplier` | `Increased` | `"Area"` | `0.30` | `OnCast` (also multiplies resolved `skill.areaOfEffect × 1.30` in `SkillComposer`) |
| `SUP012` | **Reduced Enemy Resistance** | `["All"]` | `[]` | `ResistancePenetration` | `Added` | `"All"` | `10.0` | `OnHit` |

### A.3 Status Effects & Buffs Catalog (`STE001–STE010`)

All 10 slice status definitions validate against `18` §3.2 `StatusEffectData.json` and enforce
stacking rules from `11` §6.3–§6.6 (`[D-C11]`, `[D-C13]`) and ailment shares from `19` §2.5.

| ID | Name | Category (`18` §3.2) | DamageType | BaseDPS | Ailment % of Hit (`19` §2.5) | DurationSeconds (`11` §6.3) | Stacking (`D-C11`) | MaxStacks (`D-C13`) | Modifiers / Mechanical Effect |
|---|---|---|---|---|---|---|---|---|---|
| `STE001` | **Ignite** | `DamageOverTime` | `Fire` | `0.0` | `0.30` (`30%` of Fire hit snapshot/s) | `5.0` | `HighestOnly` | `1` | Highest-DPS instance ticks; same-source reapply refreshes duration (`11` §6.4) |
| `STE002` | **Poison** | `DamageOverTime` | `Chaos` | `0.0` | `0.25` (`25%` of Chaos/Acid/Phys hit snapshot/s) | `5.0` | `Independent` | `20` | Independent ticking instances (`11` §6.4) |
| `STE003` | **Burn** | `DamageOverTime` | `Fire` | `15.0` | `0.20` (`+20%` of Fire hit snapshot/s when hit-applied) | `6.0` | `Independent` | `20` | Persistent zone or hit-applied Fire DoT (`11` §6.3, `HZ_01`) |
| `STE004` | **Bleed** | `DamageOverTime` | `Physical` | `0.0` | `0.40` (`40%` of Physical hit snapshot/s) | `8.0` | `Independent` | `20` | Physical DoT (`11` §6.3) |
| `STE005` | **Freeze** | `CrowdControl` | `Cold` | `0.0` | `0.0` | `3.0` | `SingleRefresh` | `1` | Halts action & movement (`velocity = 0`); bosses reduce duration by `50%` (`15` §6.3) |
| `STE006` | **Shock** | `Debuff` | `Lightning` | `0.0` | `0.0` | `4.0` | `SingleRefresh` | `1` | Applies `AllElementalResistance` `-15.0` (`Added`) to affected defender |
| `STE007` | **Stun** | `CrowdControl` | `Physical` | `0.0` | `0.0` | `2.0` | `SingleRefresh` | `1` | Interrupts cast/windup and halts movement for `2.0s` (`11` §4.5) |
| `STE008` | **Slow** | `Debuff` | `Cold` | `0.0` | `0.0` | `5.0` | `SingleRefresh` | `1` | `AttackSpeed` `-0.20` (`Reduced`), `SpellSpeed` `-0.20` (`Reduced`), movement speed `×0.75` |
| `STE009` | **Warlord's Might** | `Buff` | `Physical` | `0.0` | `0.0` | `8.0` | `SingleRefresh` | `1` | `DamageMultiplier` (`All`) `+0.25` (`Increased`), `AttackSpeed` `+0.15` (`Increased`) (`B01` Phase 2/3) |
| `STE010` | **Aegis Shield** | `Buff` | `Physical` | `0.0` | `0.0` | `6.0` | `SingleRefresh` | `1` | `AllElementalResistance` `+15.0` (`Added`), `BlockChance` `+15.0` (`Added`) |

---

*Document maintained by development team. Last updated: 2026-11-14*
