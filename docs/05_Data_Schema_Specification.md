# DATA SCHEMA SPECIFICATION
## Next-Generation ARPG Framework

---

## TABLE OF CONTENTS

1. [Overview](#1-overview)
2. [Schema Versioning](#2-schema-versioning)
3. [Skill Schema](#3-skill-schema)
4. [Support Schema](#4-support-schema)
5. [Item Schema](#5-item-schema)
6. [Passive Node Schema](#6-passive-node-schema)
7. [Monster Schema](#7-monster-schema)
8. [Modifier Schema](#8-modifier-schema)
9. [Validation Rules](#9-validation-rules)
10. [Example Content](#10-example-content)

---

## 1. OVERVIEW

This document defines the JSON schemas for all content types in the ARPG framework. Each schema includes:
- Required fields
- Data types
- Validation rules
- Example values

All content must pass JSON Schema validation before being loaded into the runtime.

---

## 2. SCHEMA VERSIONING

### 2.1 Version Format

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0"
}
```

**Schema Version:** Framework version (changes require code updates)
**Content Version:** Content format version (may change with new affix types, etc.)

### 2.2 Version Compatibility

| Content Version | Compatible Framework Versions |
|-----------------|-------------------------------|
| 1.0.0 | Framework 1.0.0 - 1.99.99 |
| 1.1.0 | Framework 1.1.0 - 1.99.99 |
| 2.0.0 | Framework 2.0.0+ |

---

## 3. SKILL SCHEMA

### 3.1 SkillData Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/SkillData.json",
  "$comment": "Active and Support Skill definitions",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "type": "object",
  "required": ["id", "name", "baseDamage", "tags", "cooldown", "resourceCost", "targeting"],
  "properties": {
    "id": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?SKL[0-9]{3}$",
      "description": "Unique skill identifier (e.g., SKL001 or MOD_CORE_SKL001)"
    },
    "name": {
      "type": "string",
      "minLength": 1,
      "maxLength": 50,
      "description": "Display name of the skill"
    },
    "description": {
      "type": "string",
      "maxLength": 500,
      "description": "Skill description (optional)"
    },
    "tags": {
      "type": "array",
      "items": {
        "type": "string",
        "enum": [
          "Fire", "Cold", "Lightning", "Acid", "Chaos",
          "Physical", "Poison", "Bleed", "Burn",
          "Single Target", "Area", "Projectile", "AoE", "DoT",
          "Summon", "Stun", "Slow", "Freeze",
          "Attack", "Spell"
        ]
      },
      "minItems": 1,
      "maxItems": 10,
      "description": "Skill tags for filtering and compatibility"
    },
    "requiredLevel": {
      "type": "integer",
      "minimum": 1,
      "maximum": 80,
      "default": 1,
      "description": "Minimum level to use this skill"
    },
    "requiredStrength": {
      "type": "integer",
      "minimum": 0,
      "default": 0,
      "description": "Required Strength to use"
    },
    "requiredDexterity": {
      "type": "integer",
      "minimum": 0,
      "default": 0,
      "description": "Required Dexterity to use"
    },
    "requiredIntelligence": {
      "type": "integer",
      "minimum": 0,
      "default": 0,
      "description": "Required Intelligence to use"
    },
    "baseDamage": {
      "type": "number",
      "minimum": 0,
      "description": "Base damage value"
    },
    "damageType": {
      "type": "string",
      "enum": [
        "Physical", "Fire", "Cold", "Lightning", "Acid", "Chaos"
      ],
      "description": "Type of damage dealt"
    },
    "resourceCost": {
      "type": "number",
      "minimum": 0,
      "description": "Resource cost (mana, energy, life)"
    },
    "resourceType": {
      "type": "string",
      "enum": ["Mana", "Energy", "Life", "None"],
      "default": "None",
      "description": "Type of resource consumed"
    },
    "cooldown": {
      "type": "number",
      "minimum": 0,
      "description": "Cooldown in seconds"
    },
    "castTime": {
      "type": "number",
      "minimum": 0,
      "default": 0,
      "description": "Cast time in seconds (0 = instant)"
    },
    "targeting": {
      "type": "string",
      "enum": [
        "SingleTarget", "Area", "Projectile", "AoECircle", "Line", "Cone"
      ],
      "description": "Targeting type"
    },
    "areaOfEffect": {
      "type": "number",
      "minimum": 0,
      "default": 1,
      "description": "Area of effect radius in meters (for Area/AoECircle targets)"
    },
    "projectileSpeed": {
      "type": "number",
      "minimum": 0,
      "description": "Projectile velocity in m/s (for Projectile targeting; 1 m = 64 px)"
    },
    "projectileCount": {
      "type": "integer",
      "minimum": 1,
      "maximum": 20,
      "default": 1,
      "description": "Number of projectiles fired per cast"
    },
    "pierceCount": {
      "type": "integer",
      "minimum": 0,
      "maximum": 20,
      "default": 0,
      "description": "How many targets a projectile pierces before expiring"
    },
    "coneAngleDegrees": {
      "type": "number",
      "minimum": 1,
      "maximum": 360,
      "description": "Spread angle in degrees (for Cone targeting)"
    },
    "lineWidth": {
      "type": "number",
      "minimum": 0.1,
      "description": "Beam/dash corridor width in meters (for Line targeting)"
    },
    "weaponDamageMultiplier": {
      "type": "number",
      "minimum": 0,
      "default": 1.0,
      "description": "Fraction of equipped weapon base damage added for Attack-tagged skills (D-C22)"
    },
    "multihitCount": {
      "type": "integer",
      "minimum": 1,
      "maximum": 20,
      "default": 1,
      "description": "Hits per cast (07 §11.1) [X09]"
    },
    "multihitInterval": {
      "type": "number",
      "minimum": 0,
      "default": 0,
      "description": "Seconds between multihit ticks, game clock (07 §11.1) [X09]"
    },
    "summonId": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?MON[0-9]{3}$",
      "description": "Monster spawned by Summon effects (07 §11.2) [X09]"
    },
    "summonDuration": {
      "type": "number",
      "minimum": 0,
      "description": "Seconds the summon lives, game clock (07 §11.2) [X09]"
    },
    "effects": {
      "type": "array",
      "items": {
        "$ref": "#/definitions/SkillEffect"
      },
      "description": "Effects applied on skill execution"
    },
    "supportedModifiers": {
      "type": "array",
      "items": {
        "type": "string",
        "enum": [
          "Damage", "ResourceCost", "Cooldown", "AttackSpeed", "SpellSpeed"
        ]
      },
      "description": "Categories of modifiers this skill supports"
    }
  },
  "definitions": {
    "SkillEffect": {
      "$comment": "Aligned byte-for-byte with Effect.json in 18 §3.1 (D-C18)",
      "type": "object",
      "required": ["kind"],
      "properties": {
        "kind": {
          "type": "string",
          "enum": [
            "Damage", "ApplyStatus", "RemoveStatus", "Heal", "GrantResource",
            "Summon", "Move", "ModifyStat", "PlayFeedback"
          ]
        },
        "target": {
          "type": "string",
          "enum": ["Self", "EventTarget", "Area"]
        },
        "statusId": {
          "type": "string",
          "pattern": "^(MOD_[A-Z0-9]+_)?STE[0-9]{3}$",
          "description": "StatusEffect reference (18 §3.2)"
        },
        "damageType": {
          "type": "string",
          "enum": ["Physical", "Fire", "Cold", "Lightning", "Acid", "Chaos"]
        },
        "amount": { "type": "number" },
        "durationSeconds": {
          "type": "number",
          "minimum": 0,
          "description": "Duration in seconds (0 = instant)"
        },
        "monsterId": { "type": "string", "pattern": "^(MOD_[A-Z0-9]+_)?(MON[0-9]{3}|B[0-9]{2})$" },
        "count": { "type": "integer", "minimum": 1, "maximum": 10 }
      }
    }
  }
}
```

### 3.2 Example Skill (Fireball)

```json
{
  "id": "SKL001",
  "name": "Fireball",
  "description": "Launches a fireball at a target, dealing Fire damage.",
  "tags": ["Fire", "Spell", "Single Target", "Projectile"],
  "requiredLevel": 1,
  "baseDamage": 50,
  "damageType": "Fire",
  "resourceCost": 10,
  "resourceType": "Mana",
  "cooldown": 2.0,
  "castTime": 0.5,
  "targeting": "Projectile",
  "projectileSpeed": 18.0,
  "projectileCount": 1,
  "pierceCount": 0,
  "effects": [
    {
      "kind": "ApplyStatus",
      "statusId": "STE001",
      "target": "EventTarget",
      "durationSeconds": 4.0
    }
  ],
  "supportedModifiers": ["Damage", "ResourceCost", "Cooldown"]
}
```

---

## 4. SUPPORT SCHEMA

### 4.1 SupportData Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/SupportData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "type": "object",
  "required": ["id", "name", "requiredTags", "modifiers"],
  "properties": {
    "id": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?SUP[0-9]{3}$",
      "description": "Unique support identifier (e.g., SUP001 or MOD_CORE_SUP001)"
    },
    "name": {
      "type": "string",
      "minLength": 1,
      "maxLength": 50
    },
    "description": {
      "type": "string",
      "maxLength": 500
    },
    "requiredTags": {
      "type": "array",
      "items": {
        "type": "string"
      },
      "minItems": 1,
      "description": "Skill tags required for this support to apply"
    },
    "excludedTags": {
      "type": "array",
      "items": {
        "type": "string"
      },
      "description": "Skill tags that prevent this support from applying"
    },
    "modifiers": {
      "type": "array",
      "items": {
        "$ref": "#/definitions/ModifierData"
      },
      "description": "Modifiers applied when support is linked"
    },
    "executionBehavior": {
      "type": "string",
      "enum": ["None", "OnCast", "OnComplete", "OnHit"],
      "default": "None",
      "description": "When to execute support effects"
    }
  },
  "definitions": {
    "ModifierData": {
      "type": "object",
      "required": ["id", "type", "value"],
      "properties": {
        "id": {
          "type": "string",
          "description": "Unique modifier identifier"
        },
        "type": {
          "type": "string",
          "enum": [
            "DamageMultiplier", "DamageAdded", "DamageConversion",
            "ResistancePenetration", "CriticalMultiplier", "CriticalChance",
            "AttackSpeed", "SpellSpeed", "Health", "Mana", "EnergyShield",
            "Strength", "Dexterity", "Intelligence",
            "PhysicalResistance", "FireResistance", "ColdResistance",
            "LightningResistance", "AcidResistance", "ChaosResistance", "AllElementalResistance",
            "Evasion", "Accuracy", "BlockChance", "BlockEffectiveness",
            "ResourceCost", "CooldownReduction",
            "DamageOverTime", "DamageOverTimeMultiplier"
          ],
          "$comment": "Unified 29-value ModifierType enum aligned with 11 §1.2 and 05 §8.1 (D-C03, D-C19, D-C20)"
        },
        "value": {
          "type": "number",
          "description": "Modifier value (use percentage for multipliers)"
        },
        "mode": {
          "type": "string",
          "enum": ["Added", "Increased", "Reduced", "More", "Less"],
          "default": "Increased",
          "$comment": "D-C03: replaces the increased/reduced booleans"
        },
        "appliesTo": {
          "type": "string",
          "description": "Stat category this modifier applies to (e.g. 'Fire', 'Physical', 'All')"
        },
        "priority": {
          "type": "number",
          "minimum": 0,
          "default": 0,
          "description": "Application priority (higher = applied first)"
        }
      }
    }
  }
}
```

### 4.2 Example Support (Increased Fire Damage)

```json
{
  "id": "SUP002",
  "name": "Increased Fire Damage",
  "description": "Increases Fire damage by 50%",
  "requiredTags": ["Fire"],
  "excludedTags": [],
  "modifiers": [
    {
      "id": "MOD_SUP002_001",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "appliesTo": "Fire",
      "value": 0.5,
      "priority": 0
    }
  ],
  "executionBehavior": "OnCast"
}
```

---

## 5. ITEM SCHEMA

### 5.1 ItemData Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/ItemData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "type": "object",
  "required": ["id", "baseTypeId", "rarity", "slot"],
  "properties": {
    "id": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?ITM[0-9]{3}$",
      "description": "Unique item identifier"
    },
    "name": {
      "type": "string",
      "minLength": 1,
      "maxLength": 50
    },
    "baseTypeId": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?BASE[0-9]{3}$",
      "description": "Reference to base item type"
    },
    "rarity": {
      "type": "string",
      "enum": ["Common", "Magic", "Rare", "Unique"]
    },
    "slot": {
      "type": "string",
      "enum": [
        "MainHand", "OffHand", "Helm", "Chest", "Gloves", "Boots",
        "Amulet", "RingLeft", "RingRight", "Quiver"
      ]
    },
    "requiredLevel": {
      "type": "integer",
      "minimum": 1,
      "maximum": 80,
      "default": 1
    },
    "requiredStrength": {
      "type": "integer",
      "minimum": 0,
      "default": 0
    },
    "requiredDexterity": {
      "type": "integer",
      "minimum": 0,
      "default": 0
    },
    "requiredIntelligence": {
      "type": "integer",
      "minimum": 0,
      "default": 0
    },
    "implicitModifiers": {
      "type": "array",
      "items": {
        "$ref": "#/definitions/ModifierData"
      },
      "description": "Built-in modifiers from base type"
    },
    "explicitModifiers": {
      "type": "array",
      "items": {
        "$ref": "#/definitions/ModifierData"
      },
      "description": "Affix modifiers (prefix/suffix)"
    },
    "uniqueEffects": {
      "type": "array",
      "items": {
        "$ref": "#/definitions/ModifierData"
      },
      "description": "Only for Unique items - replaces all affixes"
    },
    "prefixes": {
      "type": "array",
      "items": {
        "type": "string"
      },
      "description": "Text prefixes for display"
    },
    "suffixes": {
      "type": "array",
      "items": {
        "type": "string"
      },
      "description": "Text suffixes for display"
    }
  },
  "definitions": {
    "ModifierData": {
      "type": "object",
      "required": ["id", "type", "value"],
      "properties": {
        "id": {
          "type": "string"
        },
        "type": {
          "type": "string",
          "enum": [
            "DamageMultiplier", "DamageAdded", "DamageConversion",
            "ResistancePenetration", "CriticalMultiplier", "CriticalChance",
            "AttackSpeed", "SpellSpeed", "Health", "Mana", "EnergyShield",
            "Strength", "Dexterity", "Intelligence",
            "PhysicalResistance", "FireResistance", "ColdResistance",
            "LightningResistance", "AcidResistance", "ChaosResistance", "AllElementalResistance",
            "Evasion", "Accuracy", "BlockChance", "BlockEffectiveness",
            "ResourceCost", "CooldownReduction",
            "DamageOverTime", "DamageOverTimeMultiplier"
          ],
          "$comment": "Unified 29-value enum matching 11 §1.2 (D-C03, D-C19, D-C20)"
        },
        "mode": {
          "type": "string",
          "enum": ["Added", "Increased", "Reduced", "More", "Less"],
          "default": "Increased",
          "$comment": "D-C03"
        },
        "appliesTo": {
          "type": "string"
        },
        "value": {
          "type": "number"
        },
        "priority": {
          "type": "number",
          "minimum": 0,
          "default": 0
        }
      }
    }
  }
}
```

### 5.2 Example Item (Rare Staff — 2 Prefixes + 2 Suffixes, Tier 1–2)

```json
{
  "id": "ITM001",
  "name": "Ashen Crozier",
  "baseTypeId": "BASE002",
  "rarity": "Rare",
  "slot": "MainHand",
  "requiredLevel": 10,
  "requiredIntelligence": 20,
  "implicitModifiers": [
    {
      "id": "IMM_STAFF_001",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "appliesTo": "Spell",
      "value": 0.25,
      "priority": 0
    }
  ],
  "explicitModifiers": [
    {
      "id": "EXP_ITM001_P1",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "appliesTo": "Fire",
      "value": 0.42,
      "priority": 0
    },
    {
      "id": "EXP_ITM001_P2",
      "type": "DamageAdded",
      "mode": "Added",
      "appliesTo": "Fire",
      "value": 18,
      "priority": 0
    },
    {
      "id": "EXP_ITM001_S1",
      "type": "FireResistance",
      "mode": "Added",
      "value": 36,
      "priority": 0
    },
    {
      "id": "EXP_ITM001_S2",
      "type": "SpellSpeed",
      "mode": "Increased",
      "value": 0.16,
      "priority": 0
    }
  ],
  "prefixes": ["Scorching", "Immolating"],
  "suffixes": ["of the Furnace", "of Alacrity"]
}
```

---

## 6. PASSIVE NODE SCHEMA

### 6.1 PassiveNodeData Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/PassiveNodeData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "type": "object",
  "required": ["id", "name", "prerequisite"],
  "properties": {
    "id": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?PNS[0-9]{3}$",
      "description": "Unique passive node identifier"
    },
    "name": {
      "type": "string",
      "minLength": 1,
      "maxLength": 50
    },
    "description": {
      "type": "string",
      "maxLength": 500
    },
    "prerequisite": {
      "type": "string",
      "enum": ["None", "Linked", "Alternative"],
      "description": "Prerequisite type"
    },
    "prerequisiteNodeId": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?PNS[0-9]{3}$",
      "description": "Node ID that must be taken first (for Linked/Alternative)"
    },
    "alternativeNodes": {
      "type": "array",
      "items": {
        "type": "string",
        "pattern": "^(MOD_[A-Z0-9]+_)?PNS[0-9]{3}$"
      },
      "description": "Alternative node IDs (choose one)"
    },
    "modifiers": {
      "type": "array",
      "items": {
        "$ref": "#/definitions/ModifierData"
      },
      "description": "Effects applied when node is taken"
    },
    "isKeystone": {
      "type": "boolean",
      "default": false,
      "description": "If true, changes game mechanics"
    }
  },
  "definitions": {
    "ModifierData": {
      "$ref": "Modifier.json"
    }
  }
}
```

### 6.2 Example Passive Node

```json
{
  "id": "PNS001",
  "name": "Fire Mastery",
  "description": "+25% to Fire Damage",
  "prerequisite": "None",
  "modifiers": [
    {
      "id": "MOD_PNS001_001",
      "type": "DamageMultiplier",
      "mode": "Increased",
      "appliesTo": "Fire",
      "value": 0.25,
      "priority": 0,
      "description": "25% increased Fire Damage"
    }
  ]
}
```

---

## 7. MONSTER SCHEMA

### 7.1 MonsterData Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/MonsterData.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "type": "object",
  "required": ["id", "name", "type", "baseDamage", "health", "resistance"],
  "properties": {
    "id": {
      "type": "string",
      "pattern": "^(MOD_[A-Z0-9]+_)?(MON[0-9]{3}|B[0-9]{2}|SB[0-9]{2})$"
    },
    "name": {
      "type": "string",
      "minLength": 1,
      "maxLength": 50
    },
    "type": {
      "type": "string",
      "enum": ["Normal", "Elite", "Boss"]
    },
    "health": {
      "type": "number",
      "minimum": 1
    },
    "maxHealth": {
      "type": "number",
      "minimum": 1
    },
    "baseDamage": {
      "type": "number",
      "minimum": 0
    },
    "attackSpeed": {
      "type": "number",
      "minimum": 0,
      "default": 1
    },
    "resistance": {
      "type": "object",
      "properties": {
        "physical": {"type": "number"},
        "fire": {"type": "number"},
        "cold": {"type": "number"},
        "lightning": {"type": "number"},
        "acid": {"type": "number"},
        "chaos": {"type": "number"}
      }
    },
    "aggression": {
      "type": "number",
      "minimum": 0,
      "maximum": 100,
      "default": 50
    },
    "aiBehavior": {
      "type": "string",
      "enum": ["Aggressive", "Defensive", "Balanced"],
      "default": "Balanced"
    },
    "skills": {
      "type": "array",
      "items": {
        "type": "string",
        "pattern": "^(MOD_[A-Z0-9]+_)?SKL[0-9]{3}$"
      },
      "description": "Skills this monster can use"
    }
  }
}
```

### 7.2 Example Monster (Hollow Thrall — `AR01` Opening Pack)

```json
{
  "id": "MON001",
  "name": "Hollow Thrall",
  "type": "Normal",
  "health": 60,
  "maxHealth": 60,
  "baseDamage": 8,
  "attackSpeed": 1.0,
  "resistance": {
    "physical": 0,
    "fire": -10,
    "cold": -10,
    "lightning": -10,
    "acid": 0,
    "chaos": 0
  },
  "aggression": 50,
  "aiBehavior": "Balanced"
}
```

---

## 8. MODIFIER SCHEMA

### 8.1 ModifierDefinition Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://rpg-framework.local/schemas/ModifierDefinition.json",
  "schemaVersion": "1.0.0",
  "contentVersion": "1.0.0",
  "type": "object",
  "required": ["id", "type", "value"],
  "properties": {
    "id": {
      "type": "string",
      "description": "Unique modifier identifier"
    },
    "type": {
      "type": "string",
      "enum": [
        "DamageMultiplier", "DamageAdded", "DamageConversion",
        "ResistancePenetration", "CriticalMultiplier", "CriticalChance",
        "AttackSpeed", "SpellSpeed", "Health", "Mana", "EnergyShield",
        "Strength", "Dexterity", "Intelligence",
        "PhysicalResistance", "FireResistance", "ColdResistance",
        "LightningResistance", "AcidResistance", "ChaosResistance", "AllElementalResistance",
        "Evasion", "Accuracy", "BlockChance", "BlockEffectiveness",
        "ResourceCost", "CooldownReduction",
        "DamageOverTime", "DamageOverTimeMultiplier"
      ],
      "$comment": "Unified 29-value enum per 11 §1.2 (D-C03, D-C19, D-C20)"
    },
    "mode": {
      "type": "string",
      "enum": ["Added", "Increased", "Reduced", "More", "Less"],
      "default": "Increased",
      "$comment": "D-C03: replaces increased/reduced booleans (fixed X10)"
    },
    "appliesTo": {
      "type": "string",
      "description": "Stat category this modifier applies to (e.g. 'Fire', 'Physical', 'All')"
    },
    "value": {
      "type": "number",
      "description": "Modifier value"
    },
    "priority": {
      "type": "number",
      "minimum": 0,
      "default": 0,
      "description": "Application priority"
    },
    "description": {
      "type": "string",
      "maxLength": 200
    }
  }
}
```

---

## 9. VALIDATION RULES

### 9.1 Cross-Reference Validation

**Rule:** All ID references must exist in the content database.

JSON Schema draft-07 cannot express "value exists in another registry" — this is a
**loader-level check** (Level 2 cross-ref validation), not a schema keyword:

```
L2 Cross-Reference Check (ContentLoader, see 18 §4.1):
  for each field ending in "Id" / "Ids" in a content file:
    resolve value against the appropriate registry
      baseTypeId  → BaseItems/    skillId      → Skills/
      monsterId   → Monsters/     supportId    → Supports/
      statusId    → StatusEffects/ triggerId   → Triggers/
      lootTableId → LootTables/   spawnTableId → LootTables/
  unresolved → reject the file with: file path + field + missing id
```

> Fixed **[X07]**: the previous example used non-existent JSON Schema keywords
> (`exists`, `validate`).

### 9.2 Tag Validation

**Rule:** All skill tags must be from the allowed list (enum in §3.1, now including
`Attack` and `Spell` — see §3).

### 9.3 Range Validation

**Rule:** All numeric values must be within valid ranges (`minimum`/`maximum`
declared inline in each schema above).

```json
{
  "properties": {
    "baseDamage": {
      "minimum": 0,
      "maximum": 10000
    },
    "cooldown": {
      "minimum": 0,
      "maximum": 600
    }
  }
}
```

### 9.4 Schema Version Check

**Rule:** Content version must match framework version.

```csharp
// Runtime validation
public bool ValidateContentVersion(string contentVersion)
{
    return ContentVersion.TryParse(contentVersion, out var version) &&
           version.Major == CurrentSchemaVersion.Major;
}
```

---

## 10. EXAMPLE CONTENT STRUCTURE

```
content/
├── Schema/
│   ├── SkillData.json
│   ├── SupportData.json
│   ├── ItemData.json
│   ├── PassiveNodeData.json
│   └── MonsterData.json
├── Skills/
│   ├── SKL001_Fireball.json
│   ├── SKL002_IceNova.json
│   └── ...
├── Supports/
│   ├── SUP001_IncreasedDamage.json
│   ├── SUP002_FireDamage.json
│   └── ...
├── Items/
│   ├── ITM001_Wand.json
│   └── ...
├── Passives/
│   ├── PNS001_Strength.json
│   └── ...
└── Monsters/
    ├── MON001_HollowThrall.json
    └── ...
```

---

*Document maintained by development team. Last updated: 2026-01-01*
