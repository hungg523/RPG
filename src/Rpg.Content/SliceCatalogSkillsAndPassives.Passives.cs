using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Stats;

namespace Rpg.Content;

internal static partial class SliceCatalogSkillsAndPassives
{
    public static void PopulatePassiveTree(ContentRegistry reg)
    {
        // Branch 1: Attributes (PNS001-PNS010) — Gateway PNS001, Alt pairs (004/005, 008/009), Keystone PNS010
        AddNode(reg, "PNS001", "Gate of Vigor", "+10 Strength", "Attributes", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS001", ModifierType.Strength, ModifierMode.Added, "Strength", 10f)], false, 160, 120);
        AddNode(reg, "PNS002", "Nimble Footwork", "+10 Dexterity", "Attributes", PassivePrerequisiteKind.Linked, "PNS001", [],
            [Mod("PNS002", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 10f)], false, 240, 120);
        AddNode(reg, "PNS003", "Keen Mind", "+10 Intelligence", "Attributes", PassivePrerequisiteKind.Linked, "PNS002", [],
            [Mod("PNS003", ModifierType.Intelligence, ModifierMode.Added, "Intelligence", 10f)], false, 320, 120);
        AddNode(reg, "PNS004", "Path of Iron", "+15 Strength, +40 Health", "Attributes", PassivePrerequisiteKind.Alternative, "PNS003", ["PNS005"],
            [Mod("PNS004A", ModifierType.Strength, ModifierMode.Added, "Strength", 15f), Mod("PNS004B", ModifierType.Health, ModifierMode.Added, "Health", 40f)], false, 400, 80);
        AddNode(reg, "PNS005", "Path of Grace", "+15 Dexterity, +50 Evasion", "Attributes", PassivePrerequisiteKind.Alternative, "PNS003", ["PNS004"],
            [Mod("PNS005A", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 15f), Mod("PNS005B", ModifierType.Evasion, ModifierMode.Added, "Evasion", 50f)], false, 400, 160);
        AddNode(reg, "PNS006", "Mind Well", "+12 Intelligence, +25 Mana", "Attributes", PassivePrerequisiteKind.Linked, "PNS003", [],
            [Mod("PNS006A", ModifierType.Intelligence, ModifierMode.Added, "Intelligence", 12f), Mod("PNS006B", ModifierType.Mana, ModifierMode.Added, "Mana", 25f)], false, 480, 120);
        AddNode(reg, "PNS007", "Balanced Soul", "+8 STR / DEX / INT", "Attributes", PassivePrerequisiteKind.Linked, "PNS006", [],
            [Mod("PNS007A", ModifierType.Strength, ModifierMode.Added, "Strength", 8f), Mod("PNS007B", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 8f), Mod("PNS007C", ModifierType.Intelligence, ModifierMode.Added, "Intelligence", 8f)], false, 560, 120);
        AddNode(reg, "PNS008", "Scholar's Reservoir", "+20% Increased Mana", "Attributes", PassivePrerequisiteKind.Alternative, "PNS007", ["PNS009"],
            [Mod("PNS008", ModifierType.Mana, ModifierMode.Increased, "Mana", 0.20f)], false, 640, 80);
        AddNode(reg, "PNS009", "Titan's Frame", "+18% Increased Health", "Attributes", PassivePrerequisiteKind.Alternative, "PNS007", ["PNS008"],
            [Mod("PNS009", ModifierType.Health, ModifierMode.Increased, "Health", 0.18f)], false, 640, 160);
        AddNode(reg, "PNS010", "Omni-Stat Ascension", "+15% All Attributes & +20 Accuracy", "Attributes", PassivePrerequisiteKind.Linked, "PNS007", [],
            [Mod("PNS010A", ModifierType.Strength, ModifierMode.Increased, "Strength", 0.15f), Mod("PNS010B", ModifierType.Dexterity, ModifierMode.Increased, "Dexterity", 0.15f), Mod("PNS010C", ModifierType.Intelligence, ModifierMode.Increased, "Intelligence", 0.15f), Mod("PNS010D", ModifierType.Accuracy, ModifierMode.Added, "Accuracy", 20f)], true, 740, 120);

        // Branch 2: Combat & Crit (PNS011-PNS020) — Gateway PNS011, Alt pairs (014/015, 018/019), Keystone PNS020
        AddNode(reg, "PNS011", "Gate of Force", "+12% Damage", "Combat", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS011", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.12f)], false, 160, 260);
        AddNode(reg, "PNS012", "Precision Aim", "+30 Accuracy, +2% Crit Chance", "Combat", PassivePrerequisiteKind.Linked, "PNS011", [],
            [Mod("PNS012A", ModifierType.Accuracy, ModifierMode.Added, "Accuracy", 30f), Mod("PNS012B", ModifierType.CriticalChance, ModifierMode.Added, "All", 2f)], false, 240, 260);
        AddNode(reg, "PNS013", "Keen Edges", "+15% Damage, +4% Attack & Spell Speed", "Combat", PassivePrerequisiteKind.Linked, "PNS012", [],
            [Mod("PNS013A", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.15f), Mod("PNS013B", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.04f), Mod("PNS013C", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.04f)], false, 320, 260);
        AddNode(reg, "PNS014", "Pyre & Storm", "+25% Elemental Damage", "Combat", PassivePrerequisiteKind.Alternative, "PNS013", ["PNS015"],
            [Mod("PNS014A", ModifierType.DamageMultiplier, ModifierMode.Increased, "Fire", 0.25f), Mod("PNS014B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Cold", 0.25f), Mod("PNS014C", ModifierType.DamageMultiplier, ModifierMode.Increased, "Lightning", 0.25f)], false, 400, 220);
        AddNode(reg, "PNS015", "Shadow Brutality", "+25% Physical & Acid Damage", "Combat", PassivePrerequisiteKind.Alternative, "PNS013", ["PNS014"],
            [Mod("PNS015A", ModifierType.DamageMultiplier, ModifierMode.Increased, "Physical", 0.25f), Mod("PNS015B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.25f)], false, 400, 300);
        AddNode(reg, "PNS016", "Ruthless Strikes", "+25% Critical Multiplier", "Combat", PassivePrerequisiteKind.Linked, "PNS013", [],
            [Mod("PNS016", ModifierType.CriticalMultiplier, ModifierMode.Added, "All", 0.25f)], false, 480, 260);
        AddNode(reg, "PNS017", "Arcane Tempo", "+8% Attack Speed & +8% Spell Speed", "Combat", PassivePrerequisiteKind.Linked, "PNS016", [],
            [Mod("PNS017A", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.08f), Mod("PNS017B", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.08f)], false, 560, 260);
        AddNode(reg, "PNS018", "Piercing Focus", "+10% Resistance Penetration", "Combat", PassivePrerequisiteKind.Alternative, "PNS017", ["PNS019"],
            [Mod("PNS018", ModifierType.ResistancePenetration, ModifierMode.Added, "All", 10f)], false, 640, 220);
        AddNode(reg, "PNS019", "Executioner's Eye", "+8% Critical Chance", "Combat", PassivePrerequisiteKind.Alternative, "PNS017", ["PNS018"],
            [Mod("PNS019", ModifierType.CriticalChance, ModifierMode.Added, "All", 8f)], false, 640, 300);
        AddNode(reg, "PNS020", "Glass Shard Savant", "+20% More Hit Damage", "Combat", PassivePrerequisiteKind.Linked, "PNS017", [],
            [Mod("PNS020", ModifierType.DamageMultiplier, ModifierMode.More, "All", 0.20f)], true, 740, 260);

        // Branch 3: DoT & Ailments (PNS021-PNS030) — Gateway PNS021, Alt pair (025/026), Keystone PNS030
        AddNode(reg, "PNS021", "Gate of Decay", "+15% Damage over Time", "DoT", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS021", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.15f)], false, 160, 400);
        AddNode(reg, "PNS022", "Venomous Coating", "+18% Poison & Acid Damage", "DoT", PassivePrerequisiteKind.Linked, "PNS021", [],
            [Mod("PNS022A", ModifierType.DamageOverTime, ModifierMode.Increased, "Chaos", 0.18f), Mod("PNS022B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.18f)], false, 240, 400);
        AddNode(reg, "PNS023", "Kindled Embers", "+20% Fire DoT & Ignite Damage", "DoT", PassivePrerequisiteKind.Linked, "PNS022", [],
            [Mod("PNS023", ModifierType.DamageOverTime, ModifierMode.Increased, "Fire", 0.20f)], false, 320, 400);
        AddNode(reg, "PNS024", "Serrated Steel", "+20% Physical & Bleed DoT", "DoT", PassivePrerequisiteKind.Linked, "PNS023", [],
            [Mod("PNS024", ModifierType.DamageOverTime, ModifierMode.Increased, "Physical", 0.20f)], false, 400, 400);
        AddNode(reg, "PNS025", "Lingering Rot", "+20% Increased Chaos Damage over Time", "DoT", PassivePrerequisiteKind.Alternative, "PNS024", ["PNS026"],
            [Mod("PNS025", ModifierType.DamageOverTimeMultiplier, ModifierMode.Added, "Chaos", 0.20f)], false, 480, 360);
        AddNode(reg, "PNS026", "Flash Ignition", "+20% Fire Damage over Time Multiplier", "DoT", PassivePrerequisiteKind.Alternative, "PNS024", ["PNS025"],
            [Mod("PNS026", ModifierType.DamageOverTimeMultiplier, ModifierMode.Added, "Fire", 0.20f)], false, 480, 440);
        AddNode(reg, "PNS027", "Corrosive Blood", "+15% Physical DoT Multiplier", "DoT", PassivePrerequisiteKind.Linked, "PNS024", [],
            [Mod("PNS027", ModifierType.DamageOverTimeMultiplier, ModifierMode.Added, "Physical", 0.15f)], false, 560, 400);
        AddNode(reg, "PNS028", "Wretched Plague", "+20% DoT Damage & +5% Resistance Penetration", "DoT", PassivePrerequisiteKind.Linked, "PNS027", [],
            [Mod("PNS028A", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.20f), Mod("PNS028B", ModifierType.ResistancePenetration, ModifierMode.Added, "Chaos", 5f)], false, 640, 400);
        AddNode(reg, "PNS029", "Entropic Resonance", "+20% Increased Chaos & Acid Damage", "DoT", PassivePrerequisiteKind.Linked, "PNS028", [],
            [Mod("PNS029A", ModifierType.DamageMultiplier, ModifierMode.Increased, "Chaos", 0.20f), Mod("PNS029B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.20f)], false, 700, 400);
        AddNode(reg, "PNS030", "Rotkeeper's Pact", "+25% More Damage over Time", "DoT", PassivePrerequisiteKind.Linked, "PNS029", [],
            [Mod("PNS030", ModifierType.DamageOverTime, ModifierMode.More, "All", 0.25f)], true, 780, 400);

        // Branch 4: Defense & Utility (PNS031-PNS040) — Gateway PNS031, Alt pair (034/035), Keystone PNS040
        AddNode(reg, "PNS031", "Gate of Shelter", "+35 Health & +5% All Elemental Resistance", "Utility", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS031A", ModifierType.Health, ModifierMode.Added, "Health", 35f), Mod("PNS031B", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 5f)], false, 160, 540);
        AddNode(reg, "PNS032", "Warden's Plating", "+60 Evasion & +20 Energy Shield", "Utility", PassivePrerequisiteKind.Linked, "PNS031", [],
            [Mod("PNS032A", ModifierType.Evasion, ModifierMode.Added, "Evasion", 60f), Mod("PNS032B", ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", 20f)], false, 240, 540);
        AddNode(reg, "PNS033", "Bastion Stance", "+8% Block Chance & +8% Block Effectiveness", "Utility", PassivePrerequisiteKind.Linked, "PNS032", [],
            [Mod("PNS033A", ModifierType.BlockChance, ModifierMode.Added, "Shield", 8f), Mod("PNS033B", ModifierType.BlockEffectiveness, ModifierMode.Added, "Shield", 8f)], false, 320, 540);
        AddNode(reg, "PNS034", "Spellward", "+10% All Elemental Resistance", "Utility", PassivePrerequisiteKind.Alternative, "PNS033", ["PNS035"],
            [Mod("PNS034", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 10f)], false, 400, 500);
        AddNode(reg, "PNS035", "Voidward", "+15% Chaos & Acid Resistance", "Utility", PassivePrerequisiteKind.Alternative, "PNS033", ["PNS034"],
            [Mod("PNS035A", ModifierType.ChaosResistance, ModifierMode.Added, "Chaos", 15f), Mod("PNS035B", ModifierType.AcidResistance, ModifierMode.Added, "Acid", 15f)], false, 400, 580);
        AddNode(reg, "PNS036", "Fleet Step", "+10% Cooldown Reduction", "Utility", PassivePrerequisiteKind.Linked, "PNS033", [],
            [Mod("PNS036", ModifierType.CooldownReduction, ModifierMode.Reduced, "All", 0.10f)], false, 480, 540);
        AddNode(reg, "PNS037", "Crit Deflection", "+25% Block Effectiveness", "Utility", PassivePrerequisiteKind.Linked, "PNS036", [],
            [Mod("PNS037", ModifierType.BlockEffectiveness, ModifierMode.Added, "Shield", 25f)], false, 560, 540);
        AddNode(reg, "PNS038", "Efficiency Lens", "-12% Resource Cost", "Utility", PassivePrerequisiteKind.Linked, "PNS037", [],
            [Mod("PNS038", ModifierType.ResourceCost, ModifierMode.Reduced, "Mana", 0.12f)], false, 640, 540);
        AddNode(reg, "PNS039", "Vigilant Heart", "+15% Health & +80 Energy Shield", "Utility", PassivePrerequisiteKind.Linked, "PNS038", [],
            [Mod("PNS039A", ModifierType.Health, ModifierMode.Increased, "Health", 0.15f), Mod("PNS039B", ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", 80f)], false, 700, 540);
        AddNode(reg, "PNS040", "Aegis of Hearthfall", "+15% Block Chance & +10% All Elemental Res", "Utility", PassivePrerequisiteKind.Linked, "PNS039", [],
            [Mod("PNS040A", ModifierType.BlockChance, ModifierMode.Added, "Shield", 15f), Mod("PNS040B", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 10f)], true, 780, 540);
    }

    private static void AddNode(
        ContentRegistry reg, string id, string enName, string enDesc, string branch,
        PassivePrerequisiteKind prereq, string prereqId, IReadOnlyList<string> alts,
        IReadOnlyList<Modifier> mods, bool isKeystone, float x, float y)
    {
        string nKey = $"loc.passive.{id.ToLowerInvariant()}.name";
        string dKey = $"loc.passive.{id.ToLowerInvariant()}.desc";
        Loc.Register(nKey, enName);
        Loc.Register(dKey, enDesc);

        reg.PassiveNodes[id] = new PassiveNodeData
        {
            Id = id, Name = nKey, Description = dKey, Branch = branch,
            Prerequisite = prereq, PrerequisiteNodeId = prereqId, AlternativeNodes = alts,
            Modifiers = mods, IsKeystone = isKeystone, UiX = x, UiY = y
        };
    }
}
