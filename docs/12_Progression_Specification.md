# PROGRESSION SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** Values marked **[D-##]** come from `00_Index_and_Decision_Log.md`.
> This spec supersedes `01` §4.4/§7 (point totals were impossible at level 80) and
> `04` §2.4 (broken `PassivePointsAvailable++`).

---

## TABLE OF CONTENTS

1. [Level & Experience](#1-level--experience)
2. [Level-Up Rewards](#2-level-up-rewards)
3. [Attributes](#3-attributes)
4. [Passive Tree](#4-passive-tree)
5. [Specialization](#5-specialization)
6. [Respec](#6-respec)
7. [Implementation Notes](#7-implementation-notes)
8. [Test Cases](#8-test-cases)

---

## 1. LEVEL & EXPERIENCE

### 1.1 Basics **[D-P01]**

| Parameter | Value |
|-----------|-------|
| Maximum level (vertical slice) | **80** |
| Starting level | 1 |
| Experience source | monster kills (normal / elite / boss multipliers), area completion |
| Death penalty | none in the slice (flagged for post-slice design) |

### 1.2 Experience curve **[D-P07]**

```
NextLevelXP(L) = round(100 × L^1.8)
```

| Level → next | XP needed | Cumulative |
|--------------|-----------|------------|
| 1 → 2 | 100 | 100 |
| 10 → 11 | 6,310 | ~28,000 |
| 40 → 41 | 131,000 | ~2,400,000 |
| 79 → 80 | 268,000 | ~7,700,000 |

- This is a **placeholder tuned by the combat simulator** (`19`): the acceptance target is
  that reaching level 80 requires roughly **8–12 hours of the slice content** once monster
  XP values are authored. Adjust the exponent, never the shape (front-loaded early levels).
- XP is stored as `long` (cumulative total), not per-level remainder.

```csharp
public long ExperienceTotal { get; private set; }
public int  Level { get; private set; } = 1;

public long NextLevelXP(int level) => (long)Math.Round(100 * Math.Pow(level, 1.8));

public void GrantXP(long amount)
{
    ExperienceTotal += amount;
    while (Level < MaxLevel && ExperienceTotal >= CumulativeXPFor(Level + 1))
        ApplyLevelUp();
}
```

> Fixes **[X04]**: the sample in `04` only handled one level-up per call.

---

## 2. LEVEL-UP REWARDS **[D-P06]**

Each level-up grants:

| Reward | Amount | Notes |
|--------|--------|-------|
| Life | **+4** automatic | contributes to Health |
| Mana | **+2** automatic | contributes to MaxMana |
| Attribute points | **+3** player-distributed | see §3 |
| Passive point | only per the cadence in §4 | **no skill points** — see §4.4 |

**Skill points do not exist [D-P03].** Active and support skills are acquired as gem drops
(PoE-style). `01` §7.3 is deleted; nothing in the game consumes a "skill point".

---

## 3. ATTRIBUTES **[D-P05]**

### 3.1 Distribution

- **+3 points per level**, freely allocated among **Strength / Dexterity / Intelligence**.
- Levels 2–80 each grant 3 points → **237 points** available at level 80
  (level 1 grants none; points are granted *on* level-up).
- Allocation is part of the save file (`13`); unspent points are allowed and shown in UI.

### 3.2 Attribute effects

| Attribute | Primary effects (slice) |
|-----------|-------------------------|
| **Strength** | +2 flat Life per point, +0.5 % Physical damage per 10 points, gear/skill requirements |
| **Dexterity** | +1 Accuracy per point, +1 Evasion per point, +0.2 % critical chance per 10 points (capped +30 %), requirements |
| **Intelligence** | +2 flat Mana per point, +0.5 % Elemental damage per 10 points, +1 Energy Shield per 2 points, requirements |

Scaling constants are **balance targets** — per-point effects and share caps live in
`19` §4.4; the simulator tunes within them (never in this file).

### 3.3 Requirements gate

Gears and skills declare `requiredStrength/Dexterity/Intelligence`. Requirements are checked
on equip/cast only — **there are no class restrictions anywhere [D-I03]**; a wizard can
equip an axe if the attribute requirement is met.

---

## 4. PASSIVE TREE

### 4.1 Point budget **[D-P02]**

```
PassivePointsEarned(level) = ceil(level / 2)
```

| Level | 1 | 2 | 3 | 10 | 40 | 80 |
|-------|---|---|---|----|----|----|
| Earned | 1 | 1 | 2 | 5 | 20 | **40** |

- **40 points at cap**, matching the 40-node slice tree so the tree cannot be fully taken.
- This replaces `01` §7.1's impossible "120 points (level + 1)" **[X27]**.

```csharp
public int PassivePointsEarned  => (Level + 1) / 2;      // ceil(level/2)
public int PassivePointsSpent   { get; private set; }
public int PassivePointsAvailable => PassivePointsEarned - PassivePointsSpent;
```

> Fixes **[X03]**: `04` mutated a get-only property (`PassivePointsAvailable++`).

### 4.2 Node types (from `01` §7.1, clarified)

| Type | Rule |
|------|------|
| Standard | requires ≥1 adjacent taken node |
| Linked | requires its specific `prerequisiteNodeId` |
| **Alternative** | requires its prerequisite; taking it **locks its `alternativeNodes`** |
| Keystone | changes a rule; requires a nearby taken node; keystone cluster entered through exactly one gateway |

### 4.3 Slice tree requirements

- **40 nodes total**: 10 Attribute, 10 Combat, 10 DoT, 10 Utility (`08` A.3).
- Must contain **≥5 Alternative pairs** (mutually exclusive) — without exclusivity, 40 points
  for 40 nodes would allow taking everything and destroy build choice.
- All nodes are validated against `05` PassiveNodeData schema at content-load time.

### 4.4 No skill points **[D-P03]**

Skills come from gems. Passive nodes may *modify* skills (e.g. "Fireball has 20 % increased
area") but never *unlock* them.

---

## 5. SPECIALIZATION **[D-P04]**

| Parameter | Value |
|-----------|-------|
| Earned | **1 per level after level 10** (first at level 11) |
| Total at level 80 | **70** |
| Purpose (post-slice) | unlock advanced skill variants |
| **Vertical slice scope** | **system only** — accrual, storage and respec work; **0 specialization skills exist** |

- Fixes `01` §7.2's "80 by max level" (would require 81 levels) and `04`'s
  `SpecializationPoints++` on *every* level-up.
- `10` Phase 3 criterion is reworded: *"Specialization point accrual working (content
  deferred)"*.

```csharp
public int SpecializationPoints { get; private set; }

void ApplyLevelUp()
{
    Level++;
    Health   += 4;   MaxHealth += 4;
    Mana     += 2;   MaxMana   += 2;
    AttributePoints += 3;
    if (Level > 10) SpecializationPoints++;
}
```

---

## 6. RESPEC

| System | Respec rule |
|--------|-------------|
| Passive nodes | free respec of **any taken node** in the slice; refunded points go back to the pool; nodes unlocked only by the respecced node are refunded too (cascade) |
| Attributes | full refund available at any time (slice) |
| Specialization | full refund (slice) |

Respec is intentionally permissive in the slice; a cost (gold/items) is a post-slice
economy decision (`14`).

---

## 7. IMPLEMENTATION NOTES

- `Level`, `ExperienceTotal`, `AttributePoints` (earned/spent per attribute),
  `PassivePointsSpent`, `SpecializationPoints`, `RespecLog` are all **persisted** (`13`).
- Derived values (`PassivePointsEarned`, `NextLevelXP`) are always **recomputed from Level**
  — never stored, so a formula change cannot desync saves.
- `LevelUp` publishes `LevelUpEvent`, `PassivePointGainedEvent`,
  `SpecializationPointGainedEvent` (`04` §5.3) — after the event budget is available, i.e.
  queued for the current tick, not fired re-entrantly (see `11` §8.3).
- All progression logic lives in the **pure C# core** (no Godot), unit-tested headlessly.

---

## 8. TEST CASES

| # | Case | Expected |
|---|------|----------|
| P1 | Fresh character | Level 1, 1 passive point, 0 spent, 0 specialization |
| P2 | Grant XP equal to NextLevelXP(1) exactly | Level 2, +4 Life, +2 Mana, +3 attribute points, passive stays 1 |
| P3 | Grant 10× NextLevelXP(1) in one call | multi-level-up handled in a single `while` loop |
| P4 | Level 80 | 237 attribute points total, 40 passive points, 70 specialization points |
| P5 | Passive formula at levels 1,2,3,79,80 | 1,1,2,40,40 |
| P6 | Spend 40 passives in a tree with 5 alt pairs | cannot take both sides of any pair; availability never negative |
| P7 | Respec a middle node | cascading refund, tree valid again |
| P8 | XP at level 80 | further XP ignored, no overflow |
| P9 | Save → load at level 40 | all point pools identical; derived values recomputed identically |

---

*Document maintained by development team. Created: 2026-01-05. See `00_Index_and_Decision_Log.md` §2.2 for all [D-P##] values.*
