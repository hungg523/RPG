# COMBAT CALCULATION SPECIFICATION - FINAL
## Next-Generation ARPG Framework (PoE + Grim Dawn + Last Epoch Analysis)

---

## 1. RESEARCH SUMMARY

### 1.1 Path of Exile (PoE)
- **Crit Multiplier:** 150% player / 130% monster
- **Resist Caps:** +75% max, -75% min
- **DoT Tick Rate:** 30/sec (33ms)
- **DoT Stacking:** Same type doesn't stack (highest only), Poison stacks independently
- **Kill Credit:** First DoT applied
- **Snapshot:** Yes, finite duration DoTs snapshot

### 1.2 Grim Dawn
- **Damage Conversion:** Calculated FIRST in damage order
- **Resist System:** Additive stacking, cap at 75%
- **Armor/Pierce:** Applied after conversion
- **EHP Formula:** Health / (1 - Armor Reduction / 100)
- **DoT:** Similar to PoE, snapshot on apply

### 1.3 Last Epoch
- **DoT Stacking:** Bleed/Poison stack infinitely with individual durations
- **Crit Avoidance:** Chance to negate crit entirely
- **Crit Damage Reduction:** Caps at 100%
- **Defenses:** Health, Resistances, Block, Ward, Dodge, Frailty

---

## 2. FINAL DESIGN DECISIONS

### 2.1 Damage Calculation Order (FINAL)

```
┌─────────────────────────────────────────────────────────────┐
│                    DAMAGE CALCULATION ORDER                  │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  1.  Calculate Base Damage                                   │
│  2.  Apply Increased/Reduced Damage (multiplicative)        │
│  3.  Apply More/Less Damage (multiplicative)                │
│  4.  Apply Damage Conversion                                 │
│  5.  Calculate Resistance                                    │
│  6.  Apply Penetration                                       │
│  7.  Apply Critical Multiplier                               │
│  8.  Apply Vulnerable (if applicable)                       │
│  9.  Apply Damage Ailments (ignite, freeze, shock)          │
│ 10.  Apply other damage modifiers (additive)                │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

**Rationale:**
- **Conversion first** (Grim Dawn style) - Ensures elemental damage is calculated before resistance
- **Resistance after conversion** - Elemental damage is resisted, physical is not
- **Crit last** - Applied after all damage calculations

---

### 2.2 Resistance System (FINAL)

#### 2.2.1 Resistance Caps

| Type | Minimum | Maximum | Rationale |
|------|---------|---------|-----------|
| Player Resist | -50% | +50% | Balanced, prevents glass cannon |
| Enemy Resist | -50% | +75% | Bosses can be tanky |

**Why +75% max for enemies?**
- PoE uses +75% for boss resistance
- Grim Dawn uses +75% cap
- Prevents one-shot kills from high-damage builds

#### 2.2.2 Resistance Formula

```
Damage Taken = Damage × (100% / (100% + Resistance%))
```

**Examples:**
| Resistance | Damage Taken |
|------------|--------------|
| -50% (Vulnerable) | 150% |
| -25% | 133% |
| 0% (Neutral) | 100% |
| +25% | 80% |
| +50% | 67% |
| +75% (Max) | 57% |

#### 2.2.3 Resistance Stacking

**Additive Stacking:**
```
Total Resistance = Res1 + Res2 + Res3 + ...
Clamped: max(-50%, min(+75%, Total))
```

**Example:**
- Fire Resistance: +25%
- Fire Mastery: +10%
- Fire Armor: +15%
- **Total:** 50%

---

### 2.3 Critical Strike System (FINAL)

#### 2.3.1 Crit Multiplier

| Target Type | Base Multiplier | Rationale |
|-------------|-----------------|-----------|
| Player | 200% (2.0x) | Higher than PoE's 150%, more action-oriented |
| Monster | 200% (2.0x) | Consistent with player |

**Why 200%?**
- Grim Dawn: ~200%
- PoE: 150% player / 130% monster
- Last Epoch: 200%
- **Decision:** 200% for all (consistent, action-oriented)

#### 2.3.2 Crit Chance Formula

```
CritChance = (BaseChance + AdditionalChance) × (1 + Increased) × (1 + More)
```

**Clamp:** 0% to 100%

#### 2.3.3 Crit Avoidance (Last Epoch Feature)

**Add to our design:**
- **Crit Avoidance:** Chance to completely negate critical hits
- **Formula:** `CritChance = CritChance × (1 - CritAvoidance)`
- **Cap:** 100% avoidance

**Example:**
- Base Crit Chance: 20%
- Crit Avoidance: 30%
- **Effective Crit Chance:** 20% × 0.7 = 14%

---

### 2.4 Damage over Time (DoT) System (FINAL)

#### 2.3.1 Tick Rate

| Game | Tick Rate | Decision |
|------|-----------|----------|
| PoE | 30/sec | Slower, more tactical |
| Grim Dawn | ~30/sec | Similar to PoE |
| Last Epoch | 30/sec | Same as PoE |
| **Our Design** | **60/sec** | **Smother gameplay, faster feedback** |

**Why 60/sec?**
- Matches game tick rate
- Smoother visual feedback
- Better for action-oriented gameplay

#### 2.3.2 DoT Types

| Type | Duration | Stacking | Rationale |
|------|----------|----------|-----------|
| Poison | 5s | Independent | Classic, consistent with all games |
| Bleed | 8s | Independent | Higher duration for sustained damage |
| Burn | 6s | Independent | Fire damage DoT |
| Ignite | 5s | Highest only | PoE-style, only strongest applies |
| Freeze | Instant | Single | Crowd control, not damage |
| Shock | Instant | Single | Crowd control, not damage |

#### 2.3.3 Stacking Rules (FINAL)

**Rule 1: Independent Stacking**
```
Poison 1: 50 DPS (5s duration)
Poison 2: 60 DPS (5s duration)
Result: 60 DPS (highest only)
```

**Rule 2: Independent Duration Stacking (Like Last Epoch)**
```
Poison 1: 50 DPS (5s duration)
Poison 2: 60 DPS (5s duration)
Result: 60 DPS (10s duration)
```

**Why?**
- Last Epoch allows independent duration stacking
- More build diversity
- Encourages frequent DoT application

**Rule 3: Kill Credit**
```
First DoT applied gets kill credit
```

**Rule 4: Snapshotting**
```
DoTs snapshot values at application
Do not update if source damage changes
```

---

### 2.5 Damage Conversion (FINAL)

#### 2.5.1 Conversion Order

**Conversion is calculated BEFORE resistance:**

```
1. Calculate Base Damage
2. Apply Increased/Reduced
3. Apply Damage Conversion
4. Calculate Resistance (on converted damage)
```

**Example:**
- Base Damage: 100 Physical
- 50% conversion to Fire
- 50% conversion to Cold
- After conversion: 50 Physical + 50 Fire + 50 Cold
- **Resistance applies to each type separately**

#### 2.5.2 Conversion Types

| Type | Description | Example |
|------|-------------|---------|
| Elemental Conversion | Physical → Elemental | 50% of Physical → Fire |
| Damage Type Conversion | Elemental → Elemental | 50% of Fire → Cold |
| Total Conversion | All types | 100% conversion |

---

### 2.6 Penetration System (FINAL)

#### 2.6.1 Penetration Caps

| Type | Max Penetration | Rationale |
|------|-----------------|-----------|
| Physical Penetration | 50% | Balanced vs armor |
| Elemental Penetration | 75% | Bosses can be very resistant |

#### 2.6.2 Penetration Formula

```
Effective Resistance = Resistance - Penetration
Clamped: max(-50%, min(+75%, Effective))
```

**Example:**
- Enemy Fire Resistance: +75%
- Fire Penetration: 50%
- **Effective Resistance:** 25%
- **Damage Taken:** 100 / (100 + 25) = 80%

---

## 3. COMBINED FORMULA

### 3.1 Complete Damage Formula

```
┌─────────────────────────────────────────────────────────────┐
│                    FINAL DAMAGE FORMULA                      │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Damage = Base × (1 + Increased) × (1 + More) × Conversion │
│         × (100% / (100% + Effective Resistance)) × Crit    │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 3.2 Step-by-Step Calculation

```csharp
public HitResult CalculateDamage(
    float baseDamage,
    ICombatant attacker,
    ICombatant defender)
{
    // 1. Start with base damage
    float damage = baseDamage;
    
    // 2. Apply Increased/Reduced modifiers
    foreach (var modifier in attacker.Stats.IncreasedModifiers)
    {
        damage *= (1 + modifier.Value);
    }
    
    // 3. Apply More/Less modifiers
    foreach (var modifier in attacker.Stats.MoreModifiers)
    {
        damage *= (1 + modifier.Value);
    }
    
    // 4. Apply damage conversion
    damage = ApplyConversion(damage, attacker, defender);
    
    // 5. Calculate resistance
    float resistance = defender.GetResistance(damage.Type);
    resistance = ClampResistance(resistance, -50, 75);
    
    // 6. Apply penetration
    float penetration = attacker.GetPenetration(damage.Type);
    float effectiveResistance = resistance - penetration;
    effectiveResistance = ClampResistance(effectiveResistance, -50, 75);
    
    // 7. Apply resistance
    damage *= (100f / (100f + effectiveResistance));
    
    // 8. Apply critical multiplier
    if (IsCriticalHit(attacker))
    {
        damage *= attacker.CriticalMultiplier;
    }
    
    // 9. Apply damage ailments (ignite, freeze, shock)
    ApplyDamageAilments(damage, attacker, defender);
    
    return new HitResult { FinalDamage = damage };
}
```

---

## 4. BOSS MECHANICS DESIGN

### 4.1 Boss Structure (FINAL)

```
┌─────────────────────────────────────────────────────────────┐
│                    BOSS STRUCTURE                            │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Boss (Root)                                                 │
│  │                                                           │
│  ├─ Health (5000 HP)                                       │
│  ├─ Base Damage (100)                                      │
│  ├─ Resistance (Fire: +75%, Cold: +50%, etc.)              │
│  ├─ Phase 1 (100-67% HP)                                   │
│  │   └─ Basic attacks, no special mechanics                │
│  ├─ Phase 2 (66-33% HP)                                    │
│  │   └─ Adds AoE attacks, increased damage                │
│  ├─ Phase 3 (33-0% HP)                                     │
│  │   └─ Ultimate ability, 100% damage, 10s duration       │
│  └─ Mechanics                                               │
│      └─ OnPhaseTransition: Apply new mechanics             │
│      └─ OnKill: Drop loot, trigger events                  │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 4.2 Phase Transitions

| Phase | Health % | Duration | Mechanics |
|-------|---------|----------|-----------|
| Phase 1 | 100-67% | ~30s | Basic attacks only |
| Phase 2 | 66-33% | ~30s | AoE attacks, increased damage |
| Phase 3 | 33-0% | ~15s | Ultimate, 100% damage, 10s duration |

### 4.3 Phase 3 Ultimate

**Mechanic:**
- At 33% HP, boss activates ultimate
- **10 seconds of 100% damage**
- Boss becomes invulnerable except during 5s "vulnerable" windows
- Player must use crowd control or distance mechanics

**Example:**
- Boss deals 100% damage for 10s
- 5s "vulnerable" window where boss takes 100% damage
- Player must survive 10s and wait for vulnerable window

---

## 5. IMPLEMENTATION CHECKLIST

### 5.1 Combat Core (Phase 1)

- [ ] Base damage calculation
- [ ] Increased/Reduced modifiers
- [ ] More/Less modifiers
- [ ] Damage conversion
- [ ] Resistance calculation
- [ ] Penetration system
- [ ] Critical strike system
- [ ] Crit avoidance (Last Epoch feature)
- [ ] Hit confirmation
- [ ] Dodge mechanic

### 5.2 DoT System (Phase 1)

- [ ] Tick rate: 60/sec
- [ ] Poison DoT (5s, independent stacking)
- [ ] Bleed DoT (8s, independent stacking)
- [ ] Burn DoT (6s, independent stacking)
- [ ] Snapshot on application
- [ ] Kill credit to first DoT
- [ ] Independent duration stacking

### 5.3 Boss System (Phase 5)

- [ ] Health phases
- [ ] Phase transition triggers
- [ ] Unique mechanics per phase
- [ ] Ultimate ability (Phase 3)
- [ ] Loot drop on kill

---

## 6. KEY DIFFERENCES FROM PoE/Grim Dawn/Last Epoch

| Feature | PoE | Grim Dawn | Last Epoch | Our Design |
|---------|-----|-----------|------------|------------|
| Crit Multiplier | 150% | 200% | 200% | **200%** |
| Resist Max | +75% | +75% | +75% | **+75%** |
| Resist Min | -75% | -50% | -50% | **-50%** |
| Tick Rate | 30/sec | 30/sec | 30/sec | **60/sec** |
| Crit Avoidance | No | No | Yes | **Yes** |
| Independent DoT Stacking | No | No | Yes | **Yes** |
| Conversion Order | First | First | After | **First** |

---

## 7. REFERENCES

- [PoE Wiki - Critical Strike](https://www.poewiki.net/wiki/Critical_strike)
- [Last Epoch Wiki - Damage Over Time](https://lastepoch.fandom.com/wiki/Damage_Over_Time)
- [Grim Dawn Mechanics](https://grimdawn.fandom.com/wiki/Game_Mechanics)
- [Maxroll.gg - PoE Mechanics](https://maxroll.gg/poe/resources/mechanics)

---

*Document maintained by development team. Last updated: 2026-01-01*
