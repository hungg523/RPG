# ITEMIZATION & LOOT SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** Values marked **[D-##]** come from `00_Index_and_Decision_Log.md`.
> This spec resolves the affix-count conflict (GDD Rare=5 vs `06B`/`R1` Rare=4 vs `02`
> code 2/3) and defines what `08` Phase 4 (`AffixGenerator`, `LootGenerator`,
> `EndgameLoot`) must actually implement.

---

## TABLE OF CONTENTS

1. [Item Model](#1-item-model)
2. [Rarity & Affix Rules](#2-rarity--affix-rules)
3. [Affix Pools & Generation](#3-affix-pools--generation)
4. [Item Name Generation](#4-item-name-generation)
5. [Requirements & Equip Rules](#5-requirements--equip-rules)
6. [Loot Tables & Drop Rules](#6-loot-tables--drop-rules)
7. [Content Counts for the Slice](#7-content-counts-for-the-slice)
8. [Economy Notes](#8-economy-notes)
9. [Test Cases](#9-test-cases)

---

## 1. ITEM MODEL

### 1.1 Identity

```
Item = Base Type + Rarity + Rolled Affixes (+ Unique effects)
```

| Field | Type | Notes |
|-------|------|-------|
| `instanceId` | GUID | unique per drop; saved in `13` §2.3 |
| `baseTypeId` | `BASE###` | from `05` §5 |
| `rarity` | Common / Magic / Rare / Unique | |
| `implicitModifiers[]` | from base type | always present, never rolled |
| `prefixes[]` / `suffixes[]` | rolled affix instances | D-I01 counts |
| `uniqueId` | `UNI###` | Unique only |
| `rolledValues[]` | float per affix | affix rolls are **fixed ranges from `05`**, values saved not re-rolled |
| `requiredLevel`, `requiredStr/Dex/Int` | int | from base + affixes |

### 1.2 Item types (`01` §6.1, cleaned)

| Type | Definition |
|------|------------|
| **Base items** | templates defining slot, implicit mods, requirements, affix eligible pool |
| **Normal items** | base + rolled affixes at Common/Magic/Rare rarity |
| **Unique items** | named items; **unique effects replace all rolled affixes** (D-I01) |
| ~~Fossils~~ | removed from slice — `01` §6.1 listed "Fossils" with no mechanic anywhere; crafting materials are post-slice (`8`) |

### 1.3 Weapon type mechanics

Every weapon base belongs to a **weapon class** that decides *how* it attacks, not just
*how hard*. Weapon class is fixed by the base type (`18` §3.3 `itemClass`) and never rolled.

| Class | Slots | Hands | Base dmg range (ilvl 1 → 80) | Attack speed (aps) | Range | Implicit (example) | Special rule |
|-------|-------|-------|------------------------------|--------------------|-------|--------------------|--------------|
| **Wand** | MainHand | 1H | 3 – 45 | 1.4 | 8 m (ranged) | +10 % SpellSpeed | **Spell-only**: basic attack casts the skill in RMB; no melee swing |
| **Staff** | MainHand | 2H | 12 – 90 | 0.95 | 8 m (ranged) | +1 socket (slice: implicit = +8 % Area) | 2H: occupies OffHand; +1 support socket vs Wand |
| **Sword** | MainHand | 1H | 8 – 65 | 1.2 | 2.5 m (melee) | +5 % AttackSpeed | baseline melee; can pair with shield |
| **Dagger** | MainHand | 1H | 5 – 50 | 1.55 | 2.5 m (melee) | +8 % CriticalChance | fast, crit-oriented; can pair with shield |
| **Bow** | MainHand | 2H | 10 – 75 | 1.1 | 12 m (projectile) | +10 % Accuracy | 2H: occupies OffHand; requires Quiver in OffHand? **No** — quiver is optional bonus (`§5.2`) |
| **Shield** | OffHand | 1H | — | — | — | +15 BlockChance, +10 BlockEffectiveness | grants Block only; no damage |

**Rules**

1. **Melee vs ranged** is a property of the class (`melee` / `ranged`), consumed by the
   targeting system (`07` §2) and by AI (`15` §5.1 `minRange/maxRange`).
2. **Attack speed** is the base aps; `AttackSpeed` modifiers from `11` §1 stack on top:
   `finalAps = baseAps × (1 + ΣInc) × Π(1 + More)`.
3. **Damage range**: each swing rolls uniform `U(min, max)` as Base Damage entering the
   `11` §2 pipeline. ilvl scaling is authored per base (`+X per ilvl` linear curve).
4. **Two-handed** weapons set `hands: "TwoHand"` — enforced by `§5.2`; they trade the
   shield (and its Block) for base damage.
5. **Quiver** is its own slot (`Quiver`), never a weapon; bows work without one, quivers
   add flat/bow-tagged mods only. (Content note: slice ships 2 quiver bases — `§7`.)
6. **Class fantasy without classes**: no weapon is gated by class (`D-I03`); a low-INT
   character simply cannot meet a Staff's INT requirement — attributes are the only gate.
7. **Skill-weapon synergy** is data, not code: a skill tagged `Attack` scales off the
   equipped weapon's damage; a skill tagged `Spell` ignores weapon damage entirely and
   uses its own `baseDamage` (Wand/Staff implicit SpellSpeed still helps it).

### 1.4 Item modifier scope: local vs global

Every modifier on an item resolves to one of two scopes. The scope is declared by the
affix/base definition (`scope` field, default `Global`) — it is **never inferred from
position**.

| Scope | Meaning | Applies to | Examples |
|-------|---------|------------|----------|
| **Local** | modifies **this item's own stats** before they leave the item | the item's `Damage`, `AttackSpeed`, accuracy, armor-like implicit stats | "+12 Physical Damage" on a sword, "+20 % Attack Speed" on a bow |
| **Global** | modifies the **character's stat pool** while the item is equipped | character stats: resists, Life, crit, block, EHP contributors | "+30 Fire Resistance", "+40 Maximum Life" |

**Resolution rules**

```
1. Equip item
2. Local mods apply FIRST, inside the item:
     itemDamage  = roll(min,max) + Σ local Added
     itemAps     = baseAps × local Increased/More factors
3. The finished item values enter the character's stat aggregation
4. Global mods from all equipped items sum into the additive group (11 §1.3),
   then More/Less multiply individually
5. Derived stats (DPS, EHP, block) recomputed once per equip change — never per tick
```

- **Display rule:** tooltips show local mods *on the item's own numbers* (damage range
  and aps update live in the tooltip) and global mods as flat character additions
  (`17` §7 diff column uses the same split).
- **Anti-abuse:** a local mod can never be double-counted — the generator tags each
  affix `scope` at authoring time, and validation (`18` §4.2) rejects any `DamageAdded`
  affix without a scope.
- **Slice scope list (closed set):** `Local = { DamageAdded, AttackSpeed, SpellSpeed,
  Accuracy, weapon implicit stats }`; everything else is `Global`. No other scope kinds
  (e.g. "party-wide") exist in the slice.

---

## 2. RARITY & AFFIX RULES **[D-I01]**

| Rarity | Color | Prefixes | Suffixes | Total |
|--------|-------|----------|----------|-------|
| Common | White | 2 | 1 | **3** |
| Magic | Blue | 3 | 1 | **4** |
| Rare | Yellow | 2 | 2 | **4** |
| Unique | Orange | — | — | unique effects only |

- **Resolves** `01` §6.3 (Rare = 4P+1S = 5), `06B` §5.2 (Rare 4) and `02` §4.8
  (`GenerateAffixes(2)/(3)`): all three now agree on 3 / 4 / 4.
- Magic → Rare is a **distribution change** (deeper suffix line, e.g. a resistance + a
  utility suffix), not a raw count increase — deliberate simplification vs PoE's 6.
- A **prefix** and a **suffix** of the same stat may not both roll on one item
  (no duplicate stat stacking from one item).

---

## 3. AFFIX POOLS & GENERATION

### 3.1 Affix definition (new content type → schema in `18` §3)

```json
{
  "id": "AFX_FIRE_DMG_1",
  "slot": "prefix",
  "type": "DamageMultiplier",
  "mode": "Increased",
  "appliesTo": "Fire",
  "tiers": [
    { "ilvl": 1,  "min": 0.10, "max": 0.15 },
    { "ilvl": 20, "min": 0.16, "max": 0.22 },
    { "ilvl": 45, "min": 0.23, "max": 0.30 }
  ],
  "weight": 100,
  "tags": ["damage", "fire", "caster"]
}
```

- **`ilvl`** = item level of the dropping item (equals monster level of the killer).
- **`weight`** = relative roll weight inside the pool (standard ARPG weighting).
- **`tags`** gate which base types may roll the affix (e.g. "caster" affixes on wands/staves).

### 3.2 Generation algorithm

```
GenerateAffixes(baseType, rarity, itemLevel, rng):
  1. pool = AffixPool.For(baseType) filtered by itemLevel and tags
  2. for i in 1..PrefixCount(rarity):  pick weighted from pool.prefixes,  remove picked affix (and its stat-group) from pool
  3. for i in 1..SuffixCount(rarity):  same over pool.suffixes
  4. for each pick: roll value uniform within the best tier ≤ itemLevel
  5. assert: no duplicate stat across the item; counts match D-I01
```

- RNG comes from the **seeded combat/content RNG** (`11` §8.4) so loot is reproducible
  in tests and consistent in saves.
- If the filtered pool is smaller than the required count, fill with lower-tier entries;
  if still short, reduce to available count (log a content warning — this is a content bug).

### 3.3 Implicit modifiers

Defined by the base type, never rolled, always active. Example: Wand → `+10 % SpellSpeed`.

### 3.4 Unique items

Authored by hand in JSON (`05` + `18` addendum): fixed name, fixed base, list of
`uniqueEffects` using the unified modifier enum (`11` §1.2). Uniques **ignore** the affix
generator entirely and cannot roll prefixes/suffixes.

---

## 4. ITEM NAME GENERATION **[D-I02]**

```
Name = [Prefix display] + " " + [Base Name] + " " + [Suffix display]
Example: "Fire" + "Staff" + "of Destruction" → "Fire Staff of Destruction"
```

- Only Magic and Rare items get generated names; Common items show the plain base name.
- Rare items may use an authored "rare name pool" instead of literal affix words (post-slice
  option); the slice uses literal affix words for debuggability.
- Unique items use their authored name.

> Fixes `05` §5.2, where `"of Destruction"` was listed under `prefixes` and `"Staff"` under
> `suffixes` **[X06]**.

---

## 5. REQUIREMENTS & EQUIP RULES **[D-I03]**

### 5.1 Slots (10)

`MainHand, OffHand, Helm, Chest, Gloves, Boots, Amulet, RingLeft, RingRight, Quiver`

**No class restrictions.** `01` §6.5's "Two-handed classes" / "Rangers" entries are removed —
the game is classless; gating is attribute- and level-based only.

### 5.2 Two-handed rule

A two-handed base in `MainHand` forces `OffHand` empty (the off-hand slot is *occupied by the
weapon*, not "class-locked"). Quiver requires a `MainHand` bow-tagged weapon in the slice
content set; if no bow exists in the slice, quiver stays an empty slot (content decision in
`16`).

### 5.3 Equip validation (in order)

```
1. level requirement met?
2. STR / DEX / INT requirements met?   (from base + affixes)
3. slot free (or swap flow)?
4. two-handed rule satisfied?
→ all pass: attach, publish ItemEquipped, recompute derived stats
```

Requirements are **checked, never granted** — equipping never changes attribute requirements
no matter how many items are worn.

---

## 6. LOOT TABLES & DROP RULES

### 6.1 Drop pipeline

```
monster dies
  → roll dropChance (per monster type)
  → if success: choose rarity (weighted table §6.2)
  → choose base type (monster's loot class, filtered by area ilvl)
  → GenerateAffixes(...) or pick a Unique from the unique pool
  → spawn item instance at corpse position
```

### 6.2 Rarity weights (normal monsters)

| Rarity | Weight | Notes |
|--------|--------|-------|
| Common | 600 | |
| Magic | 300 | |
| Rare | 95 | |
| Unique | 5 | **further gated** by `uniqueDropChance` below |

### 6.3 Modifiers to rarity weights

| Source | Effect |
|--------|--------|
| Elite monster | ×3 Rare, ×2 Magic, no Common change |
| **Boss** | guaranteed: **1 Unique + 3 Rare + 10 Magic** (D-N05), plus normal rolls |
| Map modifier "Improved rarity" (`16`) | ×(1 + modifier) on Rare/Unique weights |
| Player rarity stats | post-slice (not in vertical slice) |

### 6.4 Unique drop rule

```
Unique eligible if: itemLevel >= unique.requiredItemLevel
                    AND baseType in unique.allowedBases
UniqueDropChance (normal) = 0.05 %
                            (elite) = 0.25 %
                            (boss)  = 100 % for the guaranteed unique
```
Uniques never drop below their `requiredItemLevel` — this is how the slice keeps the one
boss unique meaningful.

### 6.5 Area / map loot context

- **`itemLevel` of a drop = monster level** of the slain monster (campaign) or
  **map tier base + area modifier** (`16`).
- Endgame maps raise the floor: `itemLevel ≥ tier × 8` (values tuned in `19`).

---

## 7. CONTENT COUNTS FOR THE SLICE **[D-I04]**

**30 item definitions = 6 weapon bases + 24 armor/jewelry bases**, covering all 10 slots:

| Group | Count | Examples |
|-------|-------|----------|
| Weapon bases | 6 | Wand, Staff, Sword, Dagger, Bow, (Quiver counted as jewelry/special below) |
| Armor bases | 12 | Helm, Chest, Gloves, Boots ×3 tiers each |
| Jewelry bases | 12 | Amulet ×4, Ring ×4, Quiver ×2, Off-hand ×2 |
| Uniques (authored, extra) | 2 | 1 weapon + 1 armor (boss drop + endgame drop) |

- Fixes `08` A.4's impossible "6 Weapon bases × 5 rarities = 30" (only 4 rarities exist) —
  the30 counts **base definitions**, each of which can roll at Common/Magic/Rare.
- Each base must have: implicit mods, requirement curve, affix eligibility tags.

---

## 8. ECONOMY NOTES

| Topic | Slice decision |
|-------|----------------|
| Currency | **none** — no trading, no crafting bench, no orbs |
| Gold | **none** |
| Vendor / stash | **none** (inventory only, `17` §4) |
| Repair | none |
| Respec cost | free (`12` §6); cost is a post-slice economy lever |
| Weighting between builds | both slice archetypes must be completable with drops only — verified by `19` |

Anything not in this table is **out of scope** for the vertical slice; `09` risk RISK-3.1.2
(itemization bloat) is mitigated exactly by this restricted list.

---

## 9. TEST CASES

| # | Case | Expected |
|---|------|----------|
| I1 | Generate 10 000 Common items | exactly 2P + 1S each, zero exceptions |
| I2 | Generate 10 000 Magic / Rare | exactly 3P+1S / 2P+2S |
| I3 | Same stat twice on one item | never (generator excludes stat group) |
| I4 | itemLevel 1 vs 79 rolls | tier selection respects ilvl bounds |
| I5 | Pool smaller than required count | graceful fill + content warning |
| I6 | Unique roll below requiredItemLevel | impossible |
| I7 | Boss kill | guaranteed 1 Unique + 3 Rare + 10 Magic |
| I8 | Name assembly | "Fire Staff of Destruction" from prefix/base/suffix |
| I9 | Equip with insufficient INT | rejected with reason, no stat change |
| I10 | Two-handed in MainHand with off-hand filled | swap flow clears OffHand or rejects |
| I11 | 1000-item stress drop | no allocation spikes beyond pool budget; items pooled |
| I12 | Loot determinism | same seed + same kill order → identical items |

---

*Document maintained by development team. Created: 2026-01-05. Closes gap B3 of `00_Index_and_Decision_Log.md`.*
