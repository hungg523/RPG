# COMPREHENSIVE MECHANICS ANALYSIS
## PoE + Grim Dawn + Last Epoch - Best Practices for ARPG Design

---

## TABLE OF CONTENTS

1. [Damage Calculation Comparison](#1-damage-calculation-comparison)
2. [Resistance System Analysis](#2-resistance-system-analysis)
3. [Critical Strike Analysis](#3-critical-strike-analysis)
4. [Damage over Time (DoT) Analysis](#4-damage-over-time-dot-analysis)
5. [Item Affix System](#5-item-affix-system)
6. [Boss Encounter Design](#6-boss-encounter-design)
7. [Recommendations for Our ARPG](#7-recommendations-for-our-arpg)
8. [Implementation Priority](#8-implementation-priority)

---

## 1. DAMAGE CALCULATION COMPARISON

### 1.1 Calculation Order

| Game | Order | Key Differences |
|------|-------|-----------------|
| **PoE** | 1. Base → 2. More/Less → 3. Increased/Reduced → 4. Conversion → 5. Resist → 6. Crit | Conversion before crit |
| **Grim Dawn** | 1. Base → 2. Conversion → 3. More/Less → 4. Increased/Reduced → 5. Resist → 6. Crit | **Conversion FIRST** |
| **Last Epoch** | 1. Base → 2. More/Less → 3. Increased/Reduced → 4. Conversion → 5. Resist → 6. Crit → 7. Dodge | Dodge mechanic |
| **Our Design** | 1. Base → 2. More/Less → 3. Increased/Reduced → 4. Conversion → 5. Resist → 6. Crit | **Grim Dawn style** |

### 1.2 Key Takeaways

**✅ Adopt from Grim Dawn:**
- **Damage conversion FIRST** - Ensures elemental damage is calculated before resistance
- Physical → Elemental conversion happens before resistance check

**✅ Adopt from Last Epoch:**
- **Dodge mechanic** - Chance to completely avoid attack
- **Crit Avoidance** - Chance to negate critical hits

**⚠️ Modify from PoE:**
- PoE's damage ailments (ignite, freeze, shock) auto-apply on crit
- **Our approach:** Manual trigger system for more control

---

## 2. RESISTANCE SYSTEM ANALYSIS

### 2.1 Resistance Caps Comparison

| Game | Min | Max | Rationale |
|------|-----|-----|-----------|
| **PoE** | -75% | +75% | Very balanced, prevents glass |
| **Grim Dawn** | -50% | +75% | Slightly more forgiving on player side |
| **Last Epoch** | -50% | +75% | Same as Grim Dawn |
| **Our Design** | -50% | +75% | **Balanced approach** |

### 2.2 Resistance Stacking

**All games use additive stacking:**
```
Total Resistance = Res1 + Res2 + Res3 + ...
Clamped: max(-50%, min(+75%, Total))
```

### 2.3 Penetration System

| Game | Max Penetration | Notes |
|------|-----------------|-------|
| **PoE** | 75% | Full penetration possible |
| **Grim Dawn** | 50% | Limited penetration |
| **Last Epoch** | 75% | Same as PoE |
| **Our Design** | 75% | **PoE-style penetration** |

### 2.4 Key Takeaways

**✅ Adopt:**
- **Additive stacking** - All games agree
- **Clamping** - All games clamp to prevent extreme values
- **Penetration** - Essential for elemental builds

**⚠️ Consider:**
- **Vulnerable mechanic** - PoE has "70% less resistance"
- **Our approach:** Keep it simple, no vulnerable for now

---

## 3. CRITICAL STRIKE ANALYSIS

### 3.1 Crit Multiplier Comparison

| Game | Player | Monster | Notes |
|------|--------|---------|-------|
| **PoE** | 150% (1.5x) | 130% (1.3x) | Different for player/monster |
| **Grim Dawn** | ~200% (2.0x) | ~200% (2.0x) | Consistent |
| **Last Epoch** | 200% (2.0x) | 200% (2.0x) | Consistent |
| **Our Design** | 200% (2.0x) | 200% (2.0x) | **Consistent** |

### 3.2 Crit Chance Formula

**All games use the same formula:**
```
CritChance = (BaseChance + AdditionalChance) × (1 + Increased) × (1 + More)
```

### 3.3 Special Mechanics

| Game | Feature | Description |
|------|---------|-------------|
| **PoE** | Luck | Multiple rolls, keep best |
| **PoE** | Bifurcated | Some skills roll twice |
| **Last Epoch** | Crit Avoidance | Chance to negate crit entirely |
| **Last Epoch** | Crit Damage Reduction | Caps at 100% |
| **Our Design** | Crit Avoidance | **Adopt from LE** |

### 3.4 Key Takeaways

**✅ Adopt from Last Epoch:**
- **Crit Avoidance** - Chance to negate critical hits
- **Formula:** `EffectiveCritChance = CritChance × (1 - CritAvoidance)`

**✅ Adopt from Grim Dawn/Last Epoch:**
- **Consistent 200% multiplier** - Simpler than PoE's 150%/130%

**⚠️ Consider:**
- **Luck system** - Complex, may not need for Phase 1
- **Bifurcated crits** - Advanced mechanic, can add later

---

## 4. DAMAGE OVER TIME (DoT) ANALYSIS

### 4.1 Tick Rate Comparison

| Game | Tick Rate | Notes |
|------|-----------|-------|
| **PoE** | 30/sec (33ms) | Slower, more tactical |
| **Grim Dawn** | ~30/sec | Similar to PoE |
| **Last Epoch** | 30/sec | Same as PoE |
| **Our Design** | 60/sec | **Smother gameplay** |

### 4.2 DoT Types Comparison

| Game | Poison | Bleed | Burn | Ignite | Freeze | Shock |
|------|--------|-------|------|--------|--------|-------|
| **PoE** | 5s | 8s | 6s | 5s | Instant | Instant |
| **Grim Dawn** | 5s | 8s | 6s | 5s | Instant | Instant |
| **Last Epoch** | 5s | 8s | 6s | 5s | Instant | Instant |
| **Our Design** | 5s | 8s | 6s | 5s | Instant | Instant |

**All games agree on DoT types!**

### 4.3 Stacking Rules

| Feature | PoE | Grim Dawn | Last Epoch | Our Design |
|---------|-----|-----------|------------|------------|
| **Same type stacks?** | No (highest only) | No (highest only) | **Yes (independent duration)** | **Yes (independent duration)** |
| **Kill credit** | First DoT | First DoT | First DoT | **First DoT** |
| **Snapshot** | Yes | Yes | Yes | **Yes** |

### 4.4 Key Takeaways

**✅ Adopt from Last Epoch:**
- **Independent duration stacking** - Poison 1: 5s, Poison 2: 5s → Result: 5s (10s total)
- This encourages frequent DoT application

**✅ Adopt from all games:**
- **Snapshot on application** - DoTs don't update if source changes
- **First DoT gets kill credit**

**⚠️ Consider:**
- **Higher tick rate (60/sec)** - Smoother gameplay, but more CPU usage
- **Alternative:** Stick with 30/sec for performance

---

## 5. ITEM AFFIX SYSTEM

### 5.1 Affix Structure Comparison

| Game | Format | Example |
|------|--------|---------|
| **PoE** | Prefix + Base + Suffix | "Fire" + "Staff" + "of Destruction" |
| **Grim Dawn** | Prefix + Base + Suffix | "Fire" + "Scepter" + "of Fire" |
| **Last Epoch** | Prefix + Base + Suffix | "Fire" + "Scepter" + "of Destruction" |
| **Our Design** | Prefix + Base + Suffix | **Same as all** |

### 5.2 Rarity and Affix Count

| Game | Common | Magic | Rare | Unique |
|------|--------|-------|------|--------|
| **PoE** | 3 | 4 | 6 | Variable |
| **Grim Dawn** | 3 | 4 | 6 | Variable |
| **Last Epoch** | 3 | 4 | 6 | Variable |
| **Our Design** | 3 | 4 | 4 | Variable |

**Our Design: Simplified Rare (4 vs 6)**

### 5.3 Key Takeaways

**✅ Adopt from all games:**
- **Prefix + Base + Suffix** structure
- **Rarity-based affix count**
- **Unique items have special stats**

**⚠️ Consider:**
- **Simplified Rare affix count** - 4 instead of 6 for easier balance

---

## 6. BOSS ENCOUNTER DESIGN

### 6.1 Boss Structure Comparison

| Game | Phases | Health % | Mechanics |
|------|--------|----------|-----------|
| **PoE** | 3 | 100-67%, 66-33%, 33-0% | Unique per phase |
| **Grim Dawn** | 1-2 | Variable | Variable mechanics |
| **Last Epoch** | 3 | 100-67%, 66-33%, 33-0% | Unique per phase |
| **Our Design** | 3 | 100-67%, 66-33%, 33-0% | **Adopt from PoE/LE** |

### 6.2 Phase Design

| Phase | Health % | Duration | Mechanics |
|-------|----------|----------|-----------|
| **Phase 1** | 100-67% | ~30s | Basic attacks only |
| **Phase 2** | 66-33% | ~30s | AoE attacks, increased damage |
| **Phase 3** | 33-0% | ~15s | Ultimate, 100% damage, vulnerable windows |

### 6.3 Phase 3 Ultimate Design

**PoE/Last Epoch style:**
- At 33% HP, boss activates ultimate
- **10 seconds of 100% damage**
- **5s "vulnerable" window** where boss takes damage
- Player must survive 10s and wait for vulnerable window

### 6.4 Key Takeaways

**✅ Adopt from PoE/Last Epoch:**
- **3 phases** - Standard for boss fights
- **Phase 3 ultimate** - 100% damage with vulnerable windows
- **Clear phase transitions** - Visual feedback for each phase

**⚠️ Consider:**
- **Grim Dawn style** - Simpler, 1-2 phase bosses
- **Our approach:** 3 phases for endgame, 1-2 for regular bosses

---

## 7. RECOMMENDATIONS FOR OUR ARPG

### 7.1 Damage Calculation

**✅ FINAL DECISION:**
```
Order:
1. Base Damage
2. More/Less (multiplicative)
3. Increased/Reduced (multiplicative)
4. Damage Conversion
5. Resistance
6. Penetration
7. Critical Multiplier
8. Damage Ailments
```

**Rationale:** Grim Dawn style - conversion first ensures elemental damage is calculated before resistance

---

### 7.2 Resistance System

**✅ FINAL DECISION:**
```
Caps:
- Player: -50% to +50%
- Enemy: -50% to +75%

Formula:
Damage Taken = Damage × (100% / (100% + Resistance%))

Penetration:
Effective Resistance = Resistance - Penetration
Clamped: max(-50%, min(+75%, Effective))
```

**Rationale:** Balanced approach from all three games

---

### 7.3 Critical Strike

**✅ FINAL DECISION:**
```
Multiplier: 200% (2.0x) for all targets

Chance Formula:
CritChance = (Base + Additional) × (1 + Increased) × (1 + More)

Special:
- Crit Avoidance: Chance to negate crit entirely
- EffectiveCritChance = CritChance × (1 - CritAvoidance)
```

**Rationale:** Grim Dawn/Last Epoch style - consistent 200% + Last Epoch's crit avoidance

---

### 7.4 Damage over Time

**✅ FINAL DECISION:**
```
Tick Rate: 60/sec (16.67ms)

Types:
- Poison: 5s, independent stacking
- Bleed: 8s, independent stacking
- Burn: 6s, independent stacking
- Ignite: 5s, highest only

Stacking:
- Independent duration stacking (Last Epoch style)
- Snapshot on application
- First DoT gets kill credit
```

**Rationale:** Last Epoch style - independent duration stacking encourages build diversity

---

### 7.5 Boss Encounters

**✅ FINAL DECISION:**
```
Phases: 3
- Phase 1 (100-67%): Basic attacks
- Phase 2 (66-33%): AoE, increased damage
- Phase 3 (33-0%): Ultimate, 100% damage, vulnerable windows

Phase 3 Mechanics:
- 10s of 100% damage
- 5s vulnerable window
- Player must survive and use CC
```

**Rationale:** PoE/Last Epoch style - challenging but fair

---

### 7.6 Summary of Decisions

| Feature | Decision | Source |
|---------|----------|--------|
| Damage Order | Conversion first | Grim Dawn |
| Crit Multiplier | 200% | Grim Dawn/LE |
| Resist Caps | -50% to +75% | Balanced |
| Crit Avoidance | Yes | Last Epoch |
| DoT Tick Rate | 60/sec | Smoother gameplay |
| DoT Stacking | Independent duration | Last Epoch |
| Boss Phases | 3 | PoE/Last Epoch |
| Phase 3 | Ultimate + vulnerable | PoE/Last Epoch |

---

## 8. IMPLEMENTATION PRIORITY

### 8.1 Phase 1: Combat Core (Must Have)

- [ ] Base damage calculation
- [ ] More/Less/Increased/Reduced modifiers
- [ ] Damage conversion
- [ ] Resistance system
- [ ] Penetration system
- [ ] Critical strike (200%)
- [ ] Crit avoidance
- [ ] Hit confirmation
- [ ] Dodge mechanic

### 8.2 Phase 2: DoT System (Must Have)

- [ ] Tick rate: 60/sec
- [ ] Poison/Bleed/Burn DoTs
- [ ] Independent duration stacking
- [ ] Snapshot on application
- [ ] Kill credit to first DoT

### 8.3 Phase 3: Boss System (Must Have)

- [ ] 3-phase structure
- [ ] Phase transition triggers
- [ ] Phase 3 ultimate
- [ ] Vulnerable windows

### 8.4 Phase 4: Advanced Features (Nice to Have)

- [ ] Luck system (PoE style)
- [ ] Bifurcated crits
- [ ] Frailty mechanic (LE style)
- [x] ~~More damage types (Acid, Chaos)~~ **[X23 fixed]** — Acid & Chaos are **core**
      damage types required by the slice (D-N03); not optional

---

## 9. PERFORMANCE CONSIDERATIONS

### 9.1 Tick Rate Trade-offs

| Tick Rate | Pros | Cons |
|-----------|------|------|
| 30/sec | Lower CPU, smoother for some players | Less responsive |
| 60/sec | Very smooth, responsive | Higher CPU usage |

**Recommendation:** Start with 60/sec, optimize if needed

### 9.2 DoT Memory

**Recommendation:**
- Limit max DoTs per target: 20
- Limit max DoTs total: 100
- Clean up expired DoTs every tick

---

## 10. TESTING STRATEGY

### 10.1 Combat Simulator Tests

- [ ] Damage calculation accuracy
- [ ] Resistance calculation
- [ ] Penetration calculation
- [ ] Crit chance calculation
- [ ] DoT tick accuracy
- [ ] DoT stacking
- [ ] Kill credit

### 10.2 Integration Tests

- [ ] Skill + Support + Item combination
- [ ] Boss phase transitions
- [ ] Full damage calculation chain

### 10.3 Performance Tests

- [ ] 100+ entities
- [ ] 50+ DoTs
- [ ] 1000+ events per tick
- [ ] Memory usage under load

---

## APPENDIX: FORMULAS SUMMARY

### A.1 Damage Formula

```
Damage = Base × (1 + More) × (1 + Increased) × Conversion
        × (100% / (100% + Effective Resistance)) × Crit
```

### A.2 Resistance Formula

```
Damage Taken = Damage × (100% / (100% + Resistance%))
```

### A.3 Penetration Formula

```
Effective Resistance = Resistance - Penetration
Clamped: max(-50%, min(+75%, Effective))
```

### A.4 Crit Chance Formula

```
CritChance = (Base + Additional) × (1 + Increased) × (1 + More)
```

### A.5 Crit Avoidance Formula

```
EffectiveCritChance = CritChance × (1 - CritAvoidance)
```

### A.6 DoT Stacking (Independent Duration)

```
If multiple DoTs of same type:
- Use highest damage
- Use longest duration
```

---

*Document created: 2026-01-01*
