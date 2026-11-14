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
| **Staff** | MainHand | 2H | 12 – 90 | 0.95 | 8 m (ranged) | +25 % Increased Spell Damage (slice) | 2H: occupies OffHand; **D-I05: 0 extra sockets** (all skills hold 3 support sockets directly) |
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

| Rarity | Color | Prefixes | Suffixes | Total | Tier Eligibility (`X52`) |
|--------|-------|----------|----------|-------|--------------------------|
| Common | White | 2 | 1 | **3** | Tier 4 only (starter/baseline) |
| Magic | Blue | 3 | 1 | **4** | Tiers 3–4 |
| Rare | Yellow | 2 | 2 | **4** | Tiers 1–2 unlocked + compound pools (ensures ≥ 2× vs White at L40, `19` B13) |
| Unique | Orange | — | — | unique effects only | Fixed authored rolls |

- **Resolves** `01` §6.3 (Rare = 4P+1S = 5), `06B` §5.2 (Rare 4) and `02` §4.8
  (`GenerateAffixes(2)/(3)`): all three now agree on 3 / 4 / 4, while tier gating guarantees
  the Rare-over-White progression curve (`19` B13).
- A **prefix** and a **suffix** of the same stat may not both roll on one item
  (no duplicate stat stacking from one item).

---

## 3. AFFIX POOLS & GENERATION

### 3.1 Affix definition (schema in `18` §3.4)

```json
{
  "id": "AFX_FIRE_DMG",
  "slot": "prefix",
  "displayName": "loc.afx.fire_dmg.name",
  "scope": "Global",
  "modifier": {
    "type": "DamageMultiplier",
    "mode": "Increased",
    "appliesTo": "Fire"
  },
  "tiers": [
    { "ilvl": 1,  "min": 0.10, "max": 0.15 },
    { "ilvl": 15, "min": 0.16, "max": 0.22 },
    { "ilvl": 35, "min": 0.23, "max": 0.30 },
    { "ilvl": 60, "min": 0.31, "max": 0.40 }
  ],
  "weight": 100,
  "tags": ["damage", "fire", "caster"],
  "statGroup": "IncreasedFireDamage"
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
Name = [Highest-Tier Prefix] + " " + [Base Name] + " " + [Highest-Tier Suffix]
Example: "Fire" + "Staff" + "of Destruction" → "Fire Staff of Destruction"
```

- Only Magic and Rare items get generated names; Common items show the plain base name.
- When an item rolls multiple prefixes (Magic = 3P) or suffixes, Common/Magic name assembly uses the **highest-tier Prefix** (tie-break: lowest affix pool ID) and **highest-tier Suffix**.
- Rare items draw an authored two-word title (`14` §2.3 / `21` §11.2) or fall back to `[Highest-Tier Prefix] + [Base Name] + [Highest-Tier Suffix]` when debug mode is enabled.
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
| **Boss** | guaranteed: **1 Unique + 3 Rare + 1 Skill/Support Gem** (`D-N05`; zero currency), plus normal rolls |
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

**30 base item definitions = 6 weapon bases + 24 armor/jewelry/off-hand bases**, covering all 10 slots:

| Group | Count | IDs | Notes |
|-------|-------|-----|-------|
| Weapon bases | 6 | `BASE001–BASE006` | `Wand`, `Staff`, `Sword` (1H), `Sword` (2H), `Dagger`, `Bow` |
| Armor bases | 12 | `BASE007–BASE018` | `Helm` ×3, `Chest` ×3, `Gloves` ×3, `Boots` ×3 (STR / DEX / INT archetypes) |
| Jewelry, Quiver & Off-hand bases | 12 | `BASE019–BASE030` | `Amulet` ×4, `Ring` ×4, `Quiver` ×2, `Shield` ×2 |
| Core Affix pool | 20 | `AFX_*` (10P / 10S) | 4 tiers each (`T4` ilvl 1 → `T1` ilvl 60) |
| Uniques (authored, `21` §8.9) | 6 | `UNI001–UNI006` | Drop-restricted to bosses `B01–B06` / Ashen Reach monsters (`21` §14.4) |

### 7.1 Canonical 30 Base Items Catalog (`BASE001–BASE030`)

Every row validates against `18` §3.3 `BaseItemData.json` and restricts `implicitModifiers`
strictly to the 29-value `ModifierType` enum (`05` §8.1). Rings use `"slot": "RingLeft"` as the
nominal schema tag and can be equipped in either `RingLeft` or `RingRight` (`§5.1`).

#### Weapons (`BASE001–BASE006`)

| ID | Name | Slot / Class (`Hands`) | Damage (`min–max`) | APS | Crit% | Range (m) | Reqs (`Lvl / S / D / I`) | Size (`W×H`) | Implicit (`type / mode / appliesTo / value`) | AffixTags |
|---|---|---|---|---|---|---|---|---|---|---|
| `BASE001` | **Ashwood Wand** | `MainHand` / `Wand` (`OneHand`) | `6–12` | `1.40` | `6.0` | `8.0` | `1 / 0 / 0 / 12` | `1×3` | `SpellSpeed / Increased / Spell / 0.10` | `["Weapon","Wand","Caster","Spell"]` |
| `BASE002` | **Obsidian Staff** | `MainHand` / `Staff` (`TwoHand`) | `18–32` | `0.95` | `6.0` | `8.0` | `10 / 0 / 0 / 28` | `2×4` | `DamageMultiplier / Increased / Spell / 0.25` | `["Weapon","Staff","Caster","Spell","TwoHand"]` |
| `BASE003` | **Iron Broadsword** | `MainHand` / `Sword` (`OneHand`) | `10–18` | `1.20` | `5.0` | `2.5` | `1 / 12 / 8 / 0` | `1×3` | `AttackSpeed / Increased / Attack / 0.05` | `["Weapon","Sword","Melee","Attack"]` |
| `BASE004` | **Ashsteel Greatsword** | `MainHand` / `Sword` (`TwoHand`) | `22–38` | `1.00` | `5.0` | `2.5` | `12 / 32 / 14 / 0` | `2×4` | `DamageMultiplier / Increased / Physical / 0.20` | `["Weapon","Sword","Melee","Attack","TwoHand"]` |
| `BASE005` | **Nightglass Dagger** | `MainHand` / `Dagger` (`OneHand`) | `7–14` | `1.55` | `8.0` | `2.5` | `1 / 0 / 12 / 8` | `1×2` | `CriticalChance / Increased / All / 0.08` | `["Weapon","Dagger","Melee","Attack","Crit"]` |
| `BASE006` | **Recurve Bow** | `MainHand` / `Bow` (`TwoHand`) | `12–24` | `1.10` | `5.5` | `12.0` | `6 / 0 / 22 / 0` | `2×4` | `Accuracy / Increased / Accuracy / 0.10` | `["Weapon","Bow","Ranged","Attack","TwoHand"]` |

#### Armor (`BASE007–BASE018`, 4 slots × 3 archetypes)

| ID | Name | Slot / Class | Defenses (`Arm / Eva / ES`) | Reqs (`Lvl / S / D / I`) | Size (`W×H`) | Implicit (`type / mode / appliesTo / value`) | AffixTags |
|---|---|---|---|---|---|---|---|
| `BASE007` | **Iron Greathelm** | `Helm` / `Helm` | `45 / 0 / 0` | `4 / 16 / 0 / 0` | `2×2` | `Health / Added / Health / 15` | `["Armor","Helm","Armour","Strength","Defensive"]` |
| `BASE008` | **Stalker Hood** | `Helm` / `Helm` | `0 / 45 / 0` | `4 / 0 / 16 / 0` | `2×2` | `Accuracy / Added / Accuracy / 25` | `["Armor","Helm","Evasion","Dexterity","Defensive"]` |
| `BASE009` | **Scholar Circlet** | `Helm` / `Helm` | `0 / 0 / 25` | `4 / 0 / 0 / 16` | `2×2` | `Mana / Added / Mana / 18` | `["Armor","Helm","EnergyShield","Intelligence","Caster"]` |
| `BASE010` | **Plate Brigandine** | `Chest` / `Chest` | `110 / 0 / 0` | `8 / 28 / 0 / 0` | `2×3` | `PhysicalResistance / Added / Resistance / 5.0` | `["Armor","Chest","Armour","Strength","Defensive"]` |
| `BASE011` | **Nightleather Jerkin** | `Chest` / `Chest` | `0 / 110 / 0` | `8 / 0 / 28 / 0` | `2×3` | `Evasion / Added / Evasion / 40` | `["Armor","Chest","Evasion","Dexterity","Defensive"]` |
| `BASE012` | **Astral Robe** | `Chest` / `Chest` | `0 / 0 / 60` | `8 / 0 / 0 / 28` | `2×3` | `EnergyShield / Added / EnergyShield / 25` | `["Armor","Chest","EnergyShield","Intelligence","Caster"]` |
| `BASE013` | **Steel Gauntlets** | `Gloves` / `Gloves` | `35 / 0 / 0` | `4 / 14 / 0 / 0` | `2×2` | `AttackSpeed / Increased / Attack / 0.05` | `["Armor","Gloves","Armour","Strength","Attack"]` |
| `BASE014` | **Viper Grips** | `Gloves` / `Gloves` | `0 / 35 / 0` | `4 / 0 / 14 / 0` | `2×2` | `DamageOverTime / Increased / All / 0.12` | `["Armor","Gloves","Evasion","Dexterity","DoT"]` |
| `BASE015` | **Silk Fingerwraps** | `Gloves` / `Gloves` | `0 / 0 / 18` | `4 / 0 / 0 / 14` | `2×2` | `SpellSpeed / Increased / Spell / 0.06` | `["Armor","Gloves","EnergyShield","Intelligence","Caster"]` |
| `BASE016` | **Greaves of Ash** | `Boots` / `Boots` | `35 / 0 / 0` | `4 / 14 / 0 / 0` | `2×2` | `FireResistance / Added / Resistance / 8.0` | `["Armor","Boots","Armour","Strength","Defensive"]` |
| `BASE017` | **Windrunner Boots** | `Boots` / `Boots` | `0 / 35 / 0` | `4 / 0 / 14 / 0` | `2×2` | `Evasion / Added / Evasion / 30` | `["Armor","Boots","Evasion","Dexterity","Defensive"]` |
| `BASE018` | **Arcanist Slippers** | `Boots` / `Boots` | `0 / 0 / 18` | `4 / 0 / 0 / 14` | `2×2` | `CooldownReduction / Reduced / Cooldown / 0.05` | `["Armor","Boots","EnergyShield","Intelligence","Caster"]` |

#### Jewelry, Quivers & Off-Hands (`BASE019–BASE030`)

| ID | Name | Slot / Class | Defenses (`Arm / Eva / ES`) | Reqs (`Lvl`) | Size (`W×H`) | Implicit (`type / mode / appliesTo / value`) | AffixTags |
|---|---|---|---|---|---|---|---|
| `BASE019` | **Amber Amulet** | `Amulet` / `Amulet` | `—` | `1` | `1×1` | `Strength / Added / Strength / 15` | `["Jewelry","Amulet","Strength","Attribute"]` |
| `BASE020` | **Jade Amulet** | `Amulet` / `Amulet` | `—` | `1` | `1×1` | `Dexterity / Added / Dexterity / 15` | `["Jewelry","Amulet","Dexterity","Attribute"]` |
| `BASE021` | **Lapis Amulet** | `Amulet` / `Amulet` | `—` | `1` | `1×1` | `Intelligence / Added / Intelligence / 15` | `["Jewelry","Amulet","Intelligence","Attribute","Caster"]` |
| `BASE022` | **Onyx Amulet** | `Amulet` / `Amulet` | `—` | `12` | `1×1` | `Strength/Dexterity/Intelligence / Added / 8` | `["Jewelry","Amulet","Attribute","Defensive"]` |
| `BASE023` | **Coral Ring** | `RingLeft` / `Ring` | `—` | `1` | `1×1` | `Health / Added / Health / 25` | `["Jewelry","Ring","Defensive","Life"]` |
| `BASE024` | **Sapphire Ring** | `RingLeft` / `Ring` | `—` | `1` | `1×1` | `ColdResistance / Added / Resistance / 14.0` | `["Jewelry","Ring","Defensive","Caster"]` |
| `BASE025` | **Ruby Ring** | `RingLeft` / `Ring` | `—` | `1` | `1×1` | `FireResistance / Added / Resistance / 14.0` | `["Jewelry","Ring","Defensive","Fire"]` |
| `BASE026` | **Topaz Ring** | `RingLeft` / `Ring` | `—` | `1` | `1×1` | `LightningResistance / Added / Resistance / 14.0` | `["Jewelry","Ring","Defensive","Lightning"]` |
| `BASE027` | **Broadhead Quiver** | `Quiver` / `Quiver` | `—` | `6` | `2×3` | `DamageAdded / Added / Physical / 8.0` | `["OffHand","Quiver","Ranged","Attack"]` |
| `BASE028` | **Serpentine Quiver** | `Quiver` / `Quiver` | `—` | `12` | `2×3` | `DamageOverTime / Increased / Chaos / 0.15` | `["OffHand","Quiver","Ranged","DoT"]` |
| `BASE029` | **Iron Tower Shield** | `OffHand` / `Shield` | `60 / 0 / 0` | `4` (`16 STR`) | `2×3` | `BlockChance / Added / Shield / 15.0`, `BlockEffectiveness / Added / Shield / 10.0` | `["OffHand","Shield","Armour","Defensive"]` |
| `BASE030` | **Ward-Keeper Buckler** | `OffHand` / `Shield` | `0 / 25 / 30` | `8` (`14 DEX/INT`) | `2×2` | `BlockChance / Added / Shield / 12.0`, `AllElementalResistance / Added / Resistance / 8.0` | `["OffHand","Shield","EnergyShield","Caster","Defensive"]` |

### 7.2 Core Affix Pool Catalog (10 Prefixes + 10 Suffixes, Tiers `T4–T1`)

All 20 core affixes validate against `18` §3.4 `AffixData.json`, respect `[D-I01]` tier gates
(`T4` `ilvl ≥ 1`, `T3` `ilvl ≥ 15`, `T2` `ilvl ≥ 35`, `T1` `ilvl ≥ 60`), and declare explicit
`scope` (`Local` vs `Global`, `§1.4`) and `statGroup` exclusivity (`§2.2`).

| # | ID | Slot / Scope | Modifier (`type / mode / appliesTo`) | StatGroup | Weight | `T4` (`ilvl 1`) | `T3` (`ilvl 15`) | `T2` (`ilvl 35`) | `T1` (`ilvl 60`) | Tags |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `AFX_FLAT_PHYS_LOCAL` | `prefix` / `Local` | `DamageAdded / Added / Physical` | `LocalFlatPhysical` | `120` | `2–4` | `5–9` | `10–16` | `17–25` | `["Weapon","Attack","Melee","Ranged","Quiver"]` |
| 2 | `AFX_INC_PHYS_LOCAL` | `prefix` / `Local` | `DamageMultiplier / Increased / Physical` | `LocalPctPhysical` | `120` | `0.15–0.25` | `0.26–0.40` | `0.41–0.60` | `0.61–0.85` | `["Weapon","Attack","Melee","Ranged"]` |
| 3 | `AFX_FLAT_FIRE_SPELL` | `prefix` / `Global` | `DamageAdded / Added / Fire` | `FlatElementalSpell` | `100` | `3–6` | `7–12` | `13–20` | `21–32` | `["Wand","Staff","Caster","Amulet","Ring","damage","fire"]` |
| 4 | `AFX_FIRE_DMG` | `prefix` / `Global` | `DamageMultiplier / Increased / Fire` | `IncreasedFireDamage` | `100` | `0.10–0.15` | `0.16–0.22` | `0.23–0.30` | `0.31–0.40` | `["damage","fire","caster","Amulet","Ring"]` |
| 5 | `AFX_COLD_DMG` | `prefix` / `Global` | `DamageMultiplier / Increased / Cold` | `IncreasedColdDamage` | `100` | `0.10–0.15` | `0.16–0.22` | `0.23–0.30` | `0.31–0.40` | `["damage","cold","caster","Amulet","Ring"]` |
| 6 | `AFX_LIGHTNING_DMG` | `prefix` / `Global` | `DamageMultiplier / Increased / Lightning` | `IncreasedLightningDamage` | `100` | `0.10–0.15` | `0.16–0.22` | `0.23–0.30` | `0.31–0.40` | `["damage","lightning","caster","Amulet","Ring"]` |
| 7 | `AFX_CHAOS_DMG` | `prefix` / `Global` | `DamageMultiplier / Increased / Chaos` | `IncreasedChaosDamage` | `90` | `0.10–0.15` | `0.16–0.22` | `0.23–0.30` | `0.31–0.40` | `["damage","chaos","DoT","Amulet","Ring"]` |
| 8 | `AFX_DOT_DMG` | `prefix` / `Global` | `DamageOverTime / Increased / All` | `IncreasedDoT` | `100` | `0.10–0.16` | `0.17–0.24` | `0.25–0.34` | `0.35–0.45` | `["DoT","Weapon","Gloves","Amulet","Ring","Quiver"]` |
| 9 | `AFX_FLAT_HEALTH` | `prefix` / `Global` | `Health / Added / Health` | `FlatHealth` | `200` | `12–22` | `23–38` | `39–58` | `59–85` | `["Armor","Defensive","Amulet","Ring","Shield"]` |
| 10 | `AFX_FLAT_ES` | `prefix` / `Global` | `EnergyShield / Added / EnergyShield` | `FlatEnergyShield` | `150` | `8–16` | `17–28` | `29–44` | `45–68` | `["EnergyShield","Caster","Amulet","Ring","Shield"]` |
| 11 | `AFX_ATK_SPEED_LOCAL` | `suffix` / `Local` | `AttackSpeed / Increased / Attack` | `LocalAttackSpeed` | `110` | `0.05–0.08` | `0.09–0.13` | `0.14–0.19` | `0.20–0.26` | `["Weapon","Attack","Gloves","Quiver"]` |
| 12 | `AFX_SPELL_SPEED` | `suffix` / `Global` | `SpellSpeed / Increased / Spell` | `GlobalSpellSpeed` | `110` | `0.05–0.08` | `0.09–0.13` | `0.14–0.19` | `0.20–0.26` | `["Wand","Staff","Caster","Gloves","Amulet","Ring"]` |
| 13 | `AFX_CRIT_CHANCE` | `suffix` / `Global` | `CriticalChance / Increased / All` | `CriticalChance` | `100` | `0.08–0.14` | `0.15–0.22` | `0.23–0.32` | `0.33–0.45` | `["Weapon","Crit","Amulet","Ring","Quiver"]` |
| 14 | `AFX_CRIT_MULT` | `suffix` / `Global` | `CriticalMultiplier / Added / All` | `CriticalMultiplier` | `100` | `0.10–0.16` | `0.17–0.24` | `0.25–0.34` | `0.35–0.48` | `["Weapon","Crit","Amulet","Gloves","Quiver"]` |
| 15 | `AFX_DOT_MULT` | `suffix` / `Global` | `DamageOverTimeMultiplier / Added / All` | `DoTMultiplier` | `95` | `0.06–0.10` | `0.11–0.16` | `0.17–0.23` | `0.24–0.32` | `["DoT","Weapon","Amulet","Gloves","Quiver"]` |
| 16 | `AFX_STR` | `suffix` / `Global` | `Strength / Added / Strength` | `AttributeStrength` | `160` | `6–12` | `13–20` | `21–30` | `31–42` | `["Strength","Armor","Weapon","Amulet","Ring"]` |
| 17 | `AFX_DEX` | `suffix` / `Global` | `Dexterity / Added / Dexterity` | `AttributeDexterity` | `160` | `6–12` | `13–20` | `21–30` | `31–42` | `["Dexterity","Evasion","Weapon","Amulet","Ring","Quiver"]` |
| 18 | `AFX_INT` | `suffix` / `Global` | `Intelligence / Added / Intelligence` | `AttributeIntelligence` | `160` | `6–12` | `13–20` | `21–30` | `31–42` | `["Intelligence","Caster","Weapon","Amulet","Ring"]` |
| 19 | `AFX_FIRE_RESIST` | `suffix` / `Global` | `FireResistance / Added / Resistance` | `ElementalResistance` | `400` | `6–10` | `11–16` | `17–23` | `24–30` | `["Defensive","Armor","Amulet","Ring","Shield"]` |
| 20 | `AFX_ALL_ELE_RESIST` | `suffix` / `Global` | `AllElementalResistance / Added / Resistance` | `AllResistance` | `120` | `3–5` | `6–9` | `10–13` | `14–18` | `["Defensive","Armor","Amulet","Ring","Shield"]` |

> Cold and Lightning single-element resistances (`AFX_COLD_RESIST`, `AFX_LIGHTNING_RESIST`) reuse
> the exact tier curve and `statGroup: "ElementalResistance"` of `AFX_FIRE_RESIST` (`Weight 400`).

### 7.3 Slice Uniques Mechanical Catalog (`UNI001–UNI006`)

All 6 Uniques match `21` §8.9 canon names/lore/slots and `21` §14.4 boss drop affinities, validate
against `18` §3.12 `UniqueItemData.json`, and **bypass the affix generator** (`§3.4`).

| ID | Name (`21` §8.9) | `baseItemId` (Slot) | `requiredItemLevel` | `dropRestriction` | `uniqueEffects` (`ModifierType / mode / appliesTo / value`) |
|---|---|---|---|---|---|
| `UNI001` | **The Long Vigil** | `BASE029` Iron Tower Shield (`OffHand`) | `18` | `Boss: B01` | `BlockChance / Added / Shield / 12.0`, `BlockEffectiveness / Added / Shield / 15.0`, `FireResistance / Added / Resistance / 25.0`, `Health / Added / Health / 65` |
| `UNI002` | **Vestment of the Rapt** | `BASE012` Astral Robe (`Chest`) | `10` | `Boss: B02` | `EnergyShield / Added / EnergyShield / 55`, `DamageMultiplier / Increased / Fire / 0.30`, `SpellSpeed / Increased / Spell / 0.12`, `Mana / Added / Mana / 45` |
| `UNI003` | **Oathbound Greathelm** | `BASE007` Iron Greathelm (`Helm`) | `14` | `Boss: B03` | `Health / Added / Health / 75`, `AllElementalResistance / Added / Resistance / 15.0`, `PhysicalResistance / Added / Resistance / 12.0` |
| `UNI004` | **Hound-Tooth Dirk** | `BASE005` Nightglass Dagger (`MainHand`) | `36` | `Boss: B04` | `DamageOverTime / Increased / Chaos / 0.35`, `DamageOverTimeMultiplier / Added / Chaos / 0.25`, `AttackSpeed / Increased / Attack / 0.18`, `CriticalChance / Increased / All / 0.20` |
| `UNI005` | **Siren's Circuit** | `BASE026` Topaz Ring (`RingLeft`) | `40` | `Boss: B05` | `DamageMultiplier / Increased / Lightning / 0.35`, `ResistancePenetration / Added / Lightning / 12.0`, `CooldownReduction / Reduced / Cooldown / 0.10`, `Mana / Added / Mana / 35` |
| `UNI006` | **Signet of the Unremembered** | `BASE023` Coral Ring (`RingLeft`) | `44` | `Boss: B06` | `Health / Added / Health / 55`, `DamageOverTimeMultiplier / Added / Physical / 0.22`, `Accuracy / Added / Accuracy / 60`, `Evasion / Added / Evasion / 50` |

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
