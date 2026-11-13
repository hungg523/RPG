# PATH OF EXILE DAMAGE MECHANICS REFERENCE
## Research & Comparison for ARPG Framework

---

## TABLE OF CONTENTS

1. [Critical Strike Mechanics](#1-critical-strike-mechanics)
2. [Damage Calculation Order](#2-damage-calculation-order)
3. [Resistance System](#3-resistance-system)
4. [Damage over Time (DoT)](#4-damage-over-time-dot)
5. [Item Affix System](#5-item-affix-system)
6. [Key Differences from Our Design](#6-key-differences-from-our-design)

---

## 1. CRITICAL STRIKE MECHANICS

### 1.1 Base Multiplier

| Target Type | Base Multiplier |
|-------------|-----------------|
| Player | 150% (1.5x) |
| Monster | 130% (1.3x) |

**Our Design:** 2.0x (200%) - Higher for more action-oriented gameplay

### 1.2 Critical Strike Chance Formula

```
CriticalStrikeChance = (BaseChance + AdditionalChance) × (1 + Increased) × (1 + More)
```

**Where:**
- **BaseChance:** From character level and equipment
- **AdditionalChance:** From skills, supports, items
- **Increased:** Multiplicative modifiers (e.g., "50% increased Crit Chance")
- **More:** Multiplicative modifiers (e.g., "20% More Crit Chance")

### 1.3 Luck System

**Mechanic:** Luck allows multiple crit rolls, keeping the best result.

**Example:** With 20% luck and 40% base crit chance:
- Roll 1: 35% (miss)
- Roll 2: 45% (hit!) → Critical

### 1.4 Bifurcated Critical Strikes

**Mechanic:** Some skills perform TWO crit rolls:
- If 1st roll succeeds: Normal crit
- If 2nd roll succeeds: Extra damage doubled

**Example:** *Mystical Infusion* - 20% chance to double crit damage

### 1.5 Reduced Extra Damage

**Formula:**
```
Extra Damage = (Base Multiplier - 100%) × (1 - ReducedMultiplier)
Effective Multiplier = 100% + Extra Damage
```

**Example:** 30% reduced extra damage vs 130% monster multiplier:
1. Extra damage: 130% - 100% = 30%
2. Apply reduction: 30% × 0.7 = 21%
3. Effective multiplier: 121%

---

## 2. DAMAGE CALCULATION ORDER

### 2.1 Full Damage Order (PoE)

```
1.  Calculate Base Damage
2.  Apply More/Less Damage modifiers (multiplicative)
3.  Apply Increased/Reduced Damage modifiers (multiplicative)
4.  Apply Damage Conversion
5.  Calculate Resistance
6.  Apply Penetration
7.  Apply Critical Strike Multiplier
8.  Apply Vulnerable (increased damage taken)
9.  Apply Damage Ailments (ignite, freeze, shock)
10. Apply other damage modifiers (additive)
```

### 2.2 Our Design vs PoE

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Base Multiplier | 150% (player), 130% (monster) | 200% |
| Crit Chance Formula | (Base + Additional) × (1 + Inc) × (1 + More) | Same formula |
| Vulnerable | Yes, applied after resistance | Planned for future |
| Damage Ailments | Auto-apply on crit | Manual trigger system |

---

## 3. RESISTANCE SYSTEM

### 3.1 Resistance Ranges

| Resistance | Damage Taken | Description |
|------------|--------------|-------------|
| -50% (Vulnerable) | 150% | 50% less resistance |
| -25% | 133% | 25% less resistance |
| 0% (Neutral) | 100% | No resistance |
| +25% | 80% | 25% more resistance |
| +50% | 67% | 50% more resistance |

**Formula:**
```
Damage Taken = Damage × (100% / (100% + Resistance%))
```

### 3.2 Resistance Caps

| Type | Cap |
|------|-----|
| Maximum Resistance | +75% (PoE) / +50% (Our Design) |
| Minimum Resistance | -75% (PoE) / -50% (Our Design) |

### 3.3 Resistance Stacking

**PoE:** Additive stacking
```
Total Resistance = Res1 + Res2 + Res3 + ...
```

**Example:**
- Fire Resistance: +25%
- Fire Mastery: +10%
- Fire Armor: +15%
- **Total:** 50%

### 3.4 Penetration

**Formula:**
```
Effective Resistance = Resistance - Penetration
Clamped: max(-75%, min(+75%, Effective Resistance))
```

**Example:**
- Enemy Fire Resistance: +40%
- Fire Penetration: 30%
- **Effective:** 10%

### 3.5 Our Design vs PoE

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Max Resistance | +75% | +50% |
| Min Resistance | -75% | -50% |
| Penetration Cap | 75% | 50% |
| Stacking | Additive | Additive |

---

## 4. DAMAGE OVER TIME (DoT)

### 4.1 Tick Rate

| Game | Tick Rate |
|------|-----------|
| Path of Exile | Every 33ms (30 ticks/sec) |
| Our Design | Every 16.67ms (60 ticks/sec) |

### 4.2 DoT Types

| Type | Duration | Stacking |
|------|----------|----------|
| Poison | 5s | Independent (indefinite) |
| Bleed | 8s | Independent (indefinite) |
| Burn | 6s | Independent (indefinite) |
| Ignite | 5s | Highest damage only |
| Freeze | Instant | Single instance |
| Shock | Instant | Single instance |

### 4.3 Stacking Rules

**General Rule:** Same DoT type doesn't stack, only highest applies.

**Exceptions:**
- **Poison:** Can stack indefinitely with independent durations
- **Corrupted Blood:** Shared stack counter

**Example:**
- Poison 1: 50 DPS (5s duration)
- Poison 2: 60 DPS (5s duration)
- **Result:** 60 DPS only (highest)

### 4.4 Snapshotting

**Mechanic:** DoTs "snapshot" values when applied.

**Example:**
- Player has 100% More Fire Damage
- Apply Poison: Snapshot at 100 DPS
- Gain 50% More Fire Damage
- Poison continues at 100 DPS (not 150 DPS)

### 4.5 Kill Credit

**Rule:** First DoT applied gets kill credit.

**Example:**
- Poison applied at t=0
- Bleed applied at t=1s
- Enemy dies at t=3s
- **Kill credit:** Poison (earliest)

### 4.6 Our Design vs PoE

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Tick Rate | 30 ticks/sec | 60 ticks/sec |
| Poison Stacking | Independent | Independent |
| Bleed Stacking | Independent | Independent |
| Snapshotting | Yes | Yes |
| Kill Credit | First DoT | First DoT |

---

## 5. ITEM AFFIX SYSTEM

### 5.1 Affix Structure

```
Item Name = [Prefix] + [Base Type] + [Suffix]

Examples:
- "Fire" + "Staff" + "of Destruction"
- "Lightning" + "Jewel" + "of Evasion"
- "Chaos" + "Boots" + "of Speed"
```

### 5.2 Rarity and Affix Count

| Rarity | Color | Max Affixes |
|--------|-------|-------------|
| Common | White | 3 (2 prefixes, 1 suffix) |
| Magic | Blue | 4 (3 prefixes, 1 suffix) |
| Rare | Yellow | 6 (3 prefixes, 3 suffixes) |
| Unique | Orange | Variable (unique stats) |

### 5.3 Affix Generation

**Prefixes:**
- Damage type (Fire, Cold, Lightning, etc.)
- Stat bonuses (Strength, Dexterity, Intelligence, etc.)
- Skill bonuses (Fireball damage, etc.)

**Suffixes:**
- Damage type (of Fire, of Cold, of Lightning)
- Stat bonuses (of Life, of Mana, of Evasion)
- Special effects (of Destruction, of Accuracy, of Speed)

### 5.4 Our Design vs PoE

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Common Affixes | 3 | 3 |
| Magic Affixes | 4 | 4 |
| Rare Affixes | 6 | 4 (simplified) |
| Unique Items | Unique stats | Unique stats |
| Affix Types | Damage/Stat/Skill | Damage/Stat/Skill |

---

## 6. KEY DIFFERENCES FROM OUR DESIGN

### 6.1 Critical Strike

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Base Multiplier | 150%/130% | 200% |
| Luck System | Yes | No |
| Bifurcated Crits | Yes | No |
| Reduced Extra Damage | Yes | No |

### 6.2 Resistance

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Max Resistance | +75% | +50% |
| Min Resistance | -75% | -50% |
| Penetration Cap | 75% | 50% |

### 6.3 DoT

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Tick Rate | 30/sec | 60/sec |
| Poison Stacking | Independent | Independent |
| Snapshot | Yes | Yes |
| Kill Credit | First DoT | First DoT |

### 6.4 Item Affixes

| Aspect | PoE | Our Design |
|--------|-----|------------|
| Rare Affixes | 6 | 4 |
| Unique Items | Complex | Simplified |
| Crafting | Extensive | Minimal |

---

## 7. RECOMMENDATIONS FOR OUR ARPG

### 7.1 Keep from PoE

✅ **Adopt:**
- Additive resistance stacking
- Snapshotting for DoTs
- First DoT gets kill credit

❌ **Not adopted [X24]:**
- Luck-like system (multiple crit rolls) — our design uses a single crit roll
  (D-C04/D-C05); see §6.1 "Our Design: No"
- Bifurcated crit mechanics — same reason; kept out of the slice

### 7.2 Modify from PoE

⚠️ **Adjust:**
- Higher base crit multiplier (200% vs 150%)
- Lower resistance caps (+50% vs +75%)
- Faster tick rate (60 vs 30)
- Simpler affix system (4 vs 6 for Rare)

### 7.3 Add Our Own

➕ **Add:**
- Damage conversion system
- More damage type options (Acid, Chaos)
- Summon mechanics
- Trigger/proc system
- Map modifiers

---

## 8. REFERENCES

- [Critical Strike - PoE Wiki](https://www.poewiki.net/wiki/Critical_strike)
- [Damage over Time - PoE Wiki](https://www.poewiki.net/wiki/Damage_over_time)
- [Rarity - PoE Wiki](https://www.poewiki.net/wiki/Rarity)
- [Path of Exile 2 Mechanics Guide](https://mobalytics.gg/poe-2/guides/mechanics)
- [PoE Forum - Crit Resistance](https://www.pathofexile.com/forum/view-thread/1106635)

---

*Document created: 2026-01-01*
