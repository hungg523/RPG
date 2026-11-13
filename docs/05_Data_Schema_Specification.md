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
      "pattern": "^SKL[0-9]{3}$",
      "description": "Unique skill identifier (e.g., SKL001)"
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
          "Summon", "Stun", "Slow", "Freeze"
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
      "description": "Area of effect radius (for Area/AoE targets)"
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
      "type": "object",
      "required": ["type", "value"],
      "properties": {
        "type": {
          "type": "string",
          "enum": [
            "Damage", "Heal", "Buff", "Debuff", "DoT", "Stun", "Slow", "Freeze"
          ]
        },
        "value": {
          "type": "number",
          "description": "Effect value"
        },
        "duration": {
          "type": "number",
          "minimum": 0,
          "description": "Duration in seconds (0 = instant)"
        },
        "parameters": {
          "type": "array",
          "items": {
            "type": "string"
          },
          "description": "Additional parameters as strings"
        }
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
  "tags": ["Fire", "Single Target", "Projectile"],
  "requiredLevel": 1,
  "baseDamage": 50,
  "damageType": "Fire",
  "resourceCost": 10,
  "resourceType": "Mana",
  "cooldown": 2.0,
  "castTime": 0.5,
  "targeting": "SingleTarget",
  "areaOfEffect": 1,
  "effects": [
    {
      "type": "DoT",
      "value": 10,
      "duration": 5.0,
      "parameters": ["Burning"]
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
      "pattern": "^SUP[0-9]{3}$",
      "description": "Unique support identifier (e.g., SUP001)"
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
            "DamageMultiplier", "DamageAdded", "Resistance",
            "ResistancePenetration", "CriticalMultiplier", "CriticalChance",
            "AttackSpeed", "SpellSpeed", "Health", "Mana",
            "Strength", "Dexterity", "Intelligence", "ResourceCost",
            "CooldownReduction", "Increased", "Reduced"
          ]
        },
        "value": {
          "type": "number",
          "description": "Modifier value (use percentage for multipliers)"
        },
        "priority": {
          "type": "number",
          "minimum": 0,
          "default": 0,
          "description": "Application priority (higher = applied first)"
        },
        "increased": {
          "type": "boolean",
          "description": "True for 'More X' modifiers, False for 'X' modifiers"
        },
        "reduced": {
          "type": "boolean",
          "description": "True for 'Less X' modifiers"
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
      "value": 0.5,
      "priority": 0,
      "increased": true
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
      "pattern": "^ITM[0-9]{3}$",
      "description": "Unique item identifier"
    },
    "name": {
      "type": "string",
      "minLength": 1,
      "maxLength": 50
    },
    "baseTypeId": {
      "type": "string",
      "pattern": "^BASE[0-9]{3}$",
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
            "DamageMultiplier", "DamageAdded", "Resistance",
            "ResistancePenetration", "CriticalMultiplier", "CriticalChance",
            "AttackSpeed", "SpellSpeed", "Health", "Mana",
            "Strength", "Dexterity", "Intelligence"
          ]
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

### 5.2 Example Item (Rare Wand)

```json
{
  "id": "ITM001",
  "name": "Staff of Destruction",
  "baseTypeId": "BASE001",
  "rarity": "Rare",
  "slot": "MainHand",
  "requiredLevel": 10,
  "requiredIntelligence": 20,
  "implicitModifiers": [
    {
      "id": "IMM_WAND_001",
      "type": "SpellSpeed",
      "value": 0.1,
      "priority": 0
    }
  ],
  "explicitModifiers": [
    {
      "id": "EXP_ITM001_001",
      "type": "DamageMultiplier",
      "value": 0.25,
      "priority": 0,
      "increased": true
    },
    {
      "id": "EXP_ITM001_002",
      "type": "FireResistance",
      "value": 10,
      "priority": 0
    }
  ],
  "prefixes": ["Fire", "of Destruction"],
  "suffixes": ["Staff"]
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
      "pattern": "^PNS[0-9]{3}$",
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
      "description": "Node ID that must be taken first (for Linked/Alternative)"
    },
    "alternativeNodes": {
      "type": "array",
      "items": {
        "type": "string"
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
      "value": 0.25,
      "priority": 0,
      "increased": true,
      "description": "More Fire Damage"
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
      "pattern": "^MON[0-9]{3}$"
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
        "type": "string"
      },
      "description": "Skills this monster can use"
    }
  }
}
```

### 7.2 Example Monster

```json
{
  "id": "MON001",
  "name": "Goblin Scout",
  "type": "Normal",
  "health": 100,
  "maxHealth": 100,
  "baseDamage": 10,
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
        "DamageMultiplier", "DamageAdded", "Resistance",
        "ResistancePenetration", "CriticalMultiplier", "CriticalChance",
        "AttackSpeed", "SpellSpeed", "Health", "Mana",
        "Strength", "Dexterity", "Intelligence"
      ]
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
    "increased": {
      "type": "boolean",
      "default": false,
      "description": "True for 'More X' modifiers"
    },
    "reduced": {
      "type": "boolean",
      "default": false,
      "description": "True for 'Less X' modifiers"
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

```json
{
  "if": {
    "properties": {
      "baseTypeId": { "exists": true }
    }
  },
  "then": {
    "validate": "baseTypeId must exist in BaseItem registry"
  }
}
```

### 9.2 Tag Validation

**Rule:** All skill tags must be from the allowed list.

```json
{
  "properties": {
    "tags": {
      "items": {
        "enum": ["Fire", "Cold", "Lightning", ...]
      }
    }
  }
}
```

### 9.3 Range Validation

**Rule:** All numeric values must be within valid ranges.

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
    ├── MON001_Goblin.json
    └── ...
```

---

*Document maintained by development team. Last updated: 2026-01-01*
