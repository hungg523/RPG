using System.Numerics;
using Rpg.Core.AI;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.World;

namespace Rpg.Content;

internal static class SliceCatalogItemsAndWorld
{
    public static void PopulateItems(ContentRegistry reg)
    {
        // 6 Weapon Bases (BASE001-BASE006 per D-I04 & 08 A.4)
        AddBase(reg, "BASE001", "Apprentice Wand", ItemSlot.MainHand, ItemClass.Wand, WeaponHands.OneHand, 8, 16, 1.35f, 7.0f, 12.0f, 0, 0, 12, 1, 0, 0, 0, 1, 3,
            [Mod("IMP_BASE001", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.08f)], ["Weapon", "Wand", "Spell", "Caster"]);
        AddBase(reg, "BASE002", "Ashwood Staff", ItemSlot.MainHand, ItemClass.Staff, WeaponHands.TwoHand, 18, 34, 1.10f, 6.5f, 3.0f, 0, 0, 24, 1, 0, 0, 18, 2, 4,
            [Mod("IMP_BASE002", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.15f)], ["Weapon", "Staff", "Spell", "TwoHand"]);
        AddBase(reg, "BASE003", "Warden Shortsword", ItemSlot.MainHand, ItemClass.Sword, WeaponHands.OneHand, 14, 24, 1.30f, 5.5f, 2.5f, 0, 0, 0, 1, 12, 10, 0, 1, 3,
            [Mod("IMP_BASE003", ModifierType.Accuracy, ModifierMode.Added, "Accuracy", 25f)], ["Weapon", "Sword", "Attack", "Physical"]);
        AddBase(reg, "BASE004", "Fang Dagger", ItemSlot.MainHand, ItemClass.Dagger, WeaponHands.OneHand, 10, 20, 1.50f, 8.0f, 2.0f, 0, 0, 0, 1, 0, 14, 0, 1, 3,
            [Mod("IMP_BASE004", ModifierType.CriticalChance, ModifierMode.Added, "All", 4f)], ["Weapon", "Dagger", "Attack", "Acid", "Chaos"]);
        AddBase(reg, "BASE005", "Ashwood Longbow", ItemSlot.MainHand, ItemClass.Bow, WeaponHands.TwoHand, 16, 30, 1.25f, 6.0f, 14.0f, 0, 0, 0, 5, 0, 20, 0, 2, 4,
            [Mod("IMP_BASE005", ModifierType.Accuracy, ModifierMode.Added, "Accuracy", 40f)], ["Weapon", "Bow", "Attack", "Ranged"]);
        AddBase(reg, "BASE006", "Kite Shield", ItemSlot.OffHand, ItemClass.Shield, WeaponHands.OneHand, 0, 0, 1.0f, 0f, 0f, 60, 20, 20, 1, 14, 0, 0, 2, 3,
            [Mod("IMP_BASE006", ModifierType.BlockChance, ModifierMode.Added, "Shield", 20f)], ["OffHand", "Shield", "Armour", "Defensive"]);

        // 12 Armor Bases (BASE007-BASE018: Helm, Chest, Gloves, Boots)
        AddBase(reg, "BASE007", "Ashen Cap", ItemSlot.Helm, ItemClass.Helm, WeaponHands.OneHand, 0, 0, 1, 0, 0, 18, 12, 8, 1, 0, 0, 0, 2, 2, [], ["Armour", "Helm", "Defensive"]);
        AddBase(reg, "BASE008", "Warden Greathelm", ItemSlot.Helm, ItemClass.Helm, WeaponHands.OneHand, 0, 0, 1, 0, 0, 52, 0, 16, 12, 26, 0, 0, 2, 2, [], ["Armour", "Helm", "Strength", "Defensive"]);
        AddBase(reg, "BASE009", "Cinder Circlet", ItemSlot.Helm, ItemClass.Helm, WeaponHands.OneHand, 0, 0, 1, 0, 0, 8, 18, 34, 15, 0, 0, 28, 2, 2, [], ["Armour", "Helm", "Caster", "Defensive"]);
        AddBase(reg, "BASE010", "Tattered Gambeson", ItemSlot.Chest, ItemClass.Chest, WeaponHands.OneHand, 0, 0, 1, 0, 0, 30, 28, 12, 1, 0, 0, 0, 2, 3, [], ["Armour", "Chest", "Defensive"]);
        AddBase(reg, "BASE011", "Rapt Vestment", ItemSlot.Chest, ItemClass.Chest, WeaponHands.OneHand, 0, 0, 1, 0, 0, 42, 35, 64, 18, 0, 0, 32, 2, 3, [], ["Armour", "Chest", "Caster", "Defensive"]);
        AddBase(reg, "BASE012", "Keep Brigandine", ItemSlot.Chest, ItemClass.Chest, WeaponHands.OneHand, 0, 0, 1, 0, 0, 110, 65, 22, 26, 36, 20, 0, 2, 3, [], ["Armour", "Chest", "Strength", "Defensive"]);
        AddBase(reg, "BASE013", "Leather Wraps", ItemSlot.Gloves, ItemClass.Gloves, WeaponHands.OneHand, 0, 0, 1, 0, 0, 12, 24, 6, 1, 0, 0, 0, 2, 2, [], ["Armour", "Gloves", "Attack", "Defensive"]);
        AddBase(reg, "BASE014", "Miasma Mitts", ItemSlot.Gloves, ItemClass.Gloves, WeaponHands.OneHand, 0, 0, 1, 0, 0, 18, 42, 22, 16, 0, 24, 18, 2, 2, [], ["Armour", "Gloves", "Acid", "Defensive"]);
        AddBase(reg, "BASE015", "Garrison Gauntlets", ItemSlot.Gloves, ItemClass.Gloves, WeaponHands.OneHand, 0, 0, 1, 0, 0, 44, 14, 10, 22, 28, 0, 0, 2, 2, [], ["Armour", "Gloves", "Strength", "Defensive"]);
        AddBase(reg, "BASE016", "Furrow Boots", ItemSlot.Boots, ItemClass.Boots, WeaponHands.OneHand, 0, 0, 1, 0, 0, 14, 24, 6, 1, 0, 0, 0, 2, 2, [], ["Armour", "Boots", "Defensive"]);
        AddBase(reg, "BASE017", "Stalker Greaves", ItemSlot.Boots, ItemClass.Boots, WeaponHands.OneHand, 0, 0, 1, 0, 0, 24, 55, 10, 14, 0, 24, 0, 2, 2, [], ["Armour", "Boots", "Evasion", "Defensive"]);
        AddBase(reg, "BASE018", "Synod Slippers", ItemSlot.Boots, ItemClass.Boots, WeaponHands.OneHand, 0, 0, 1, 0, 0, 12, 28, 38, 20, 0, 0, 28, 2, 2, [], ["Armour", "Boots", "Caster", "Defensive"]);

        // 12 Jewelry & OffHand/Quiver Bases (BASE019-BASE030)
        AddBase(reg, "BASE019", "Ashglass Charm", ItemSlot.Amulet, ItemClass.Amulet, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 10, 1, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE019", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 4f)], ["Jewelry", "Amulet", "Defensive", "Caster"]);
        AddBase(reg, "BASE020", "Warden Talisman", ItemSlot.Amulet, ItemClass.Amulet, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 10, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE020", ModifierType.Health, ModifierMode.Added, "Health", 20f)], ["Jewelry", "Amulet", "Strength", "Attack"]);
        AddBase(reg, "BASE021", "Cinder Locket", ItemSlot.Amulet, ItemClass.Amulet, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 18, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE021", ModifierType.DamageMultiplier, ModifierMode.Increased, "Fire", 0.12f)], ["Jewelry", "Amulet", "Spell", "Caster"]);
        AddBase(reg, "BASE022", "Crypt Pendant", ItemSlot.Amulet, ItemClass.Amulet, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 25, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE022", ModifierType.DamageOverTime, ModifierMode.Increased, "Chaos", 0.12f)], ["Jewelry", "Amulet", "Chaos", "Acid"]);
        AddBase(reg, "BASE023", "Iron Band", ItemSlot.RingLeft, ItemClass.Ring, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE023", ModifierType.DamageAdded, ModifierMode.Added, "Physical", 2f)], ["Jewelry", "Ring", "Attack"]);
        AddBase(reg, "BASE024", "Siren Loop", ItemSlot.RingLeft, ItemClass.Ring, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 8, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE024", ModifierType.LightningResistance, ModifierMode.Added, "Lightning", 10f)], ["Jewelry", "Ring", "Defensive"]);
        AddBase(reg, "BASE025", "Soot Signet", ItemSlot.RingLeft, ItemClass.Ring, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 14, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE025", ModifierType.FireResistance, ModifierMode.Added, "Fire", 10f)], ["Jewelry", "Ring", "Fire"]);
        AddBase(reg, "BASE026", "Veilstone Ring", ItemSlot.RingLeft, ItemClass.Ring, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 22, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE026", ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", 16f)], ["Jewelry", "Ring", "Caster"]);
        AddBase(reg, "BASE027", "Rime Ring", ItemSlot.RingLeft, ItemClass.Ring, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 16, 0, 0, 0, 1, 1,
            [Mod("IMP_BASE027", ModifierType.ColdResistance, ModifierMode.Added, "Cold", 10f)], ["Jewelry", "Ring", "Cold"]);
        AddBase(reg, "BASE028", "Ranger Quiver", ItemSlot.Quiver, ItemClass.Quiver, WeaponHands.OneHand, 0, 0, 1, 0, 0, 0, 0, 0, 5, 0, 14, 0, 2, 3,
            [Mod("IMP_BASE028", ModifierType.DamageMultiplier, ModifierMode.Increased, "Attack", 0.10f)], ["Quiver", "Attack", "Ranged"]);
        AddBase(reg, "BASE029", "Bonehead Shield", ItemSlot.OffHand, ItemClass.Shield, WeaponHands.OneHand, 0, 0, 1, 0, 0, 85, 30, 25, 16, 20, 0, 0, 2, 3,
            [Mod("IMP_BASE029", ModifierType.BlockChance, ModifierMode.Added, "Shield", 24f)], ["OffHand", "Shield", "Defensive"]);
        AddBase(reg, "BASE030", "Focus Grimoire", ItemSlot.OffHand, ItemClass.Shield, WeaponHands.OneHand, 0, 0, 1, 0, 0, 10, 15, 55, 18, 0, 0, 24, 2, 2,
            [Mod("IMP_BASE030", ModifierType.Mana, ModifierMode.Added, "Mana", 35f)], ["OffHand", "Caster", "Spell"]);

        // 20 Core Affixes (`14` §7: 10 Prefixes + 10 Suffixes with distinct statGroup and Local vs Global scopes)
        AddAffix(reg, "AFX_FLAT_PHYS", AffixSlotKind.Prefix, "Jagged", AffixScope.Local, ModifierType.DamageAdded, ModifierMode.Added, "Physical", "FlatPhysical", 450, ["Weapon"],
            Tiers((1, 2, 4), (15, 5, 8), (35, 9, 13), (60, 14, 20)));
        AddAffix(reg, "AFX_PCT_PHYS", AffixSlotKind.Prefix, "Heavy", AffixScope.Local, ModifierType.DamageMultiplier, ModifierMode.Increased, "Physical", "PctPhysical", 420, ["Weapon"],
            Tiers((1, 0.10f, 0.18f), (15, 0.20f, 0.30f), (35, 0.32f, 0.45f), (60, 0.48f, 0.65f)));
        AddAffix(reg, "AFX_FLAT_HEALTH", AffixSlotKind.Prefix, "Stalwart", AffixScope.Global, ModifierType.Health, ModifierMode.Added, "Health", "FlatHealth", 500, ["Armour", "Jewelry", "OffHand"],
            Tiers((1, 15, 25), (15, 28, 42), (35, 45, 65), (60, 70, 95)));
        AddAffix(reg, "AFX_FLAT_MANA", AffixSlotKind.Prefix, "Luminous", AffixScope.Global, ModifierType.Mana, ModifierMode.Added, "Mana", "FlatMana", 450, ["Caster", "Jewelry", "OffHand", "Weapon"],
            Tiers((1, 10, 18), (15, 20, 32), (35, 34, 48), (60, 50, 70)));
        AddAffix(reg, "AFX_FLAT_ES", AffixSlotKind.Prefix, "Warded", AffixScope.Local, ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", "LocalES", 400, ["Armour", "OffHand"],
            Tiers((1, 8, 14), (15, 16, 26), (35, 28, 42), (60, 44, 64)));
        AddAffix(reg, "AFX_FLAT_EVA", AffixSlotKind.Prefix, "Fleet", AffixScope.Local, ModifierType.Evasion, ModifierMode.Added, "Evasion", "LocalEvasion", 400, ["Armour", "OffHand"],
            Tiers((1, 12, 22), (15, 25, 40), (35, 44, 68), (60, 72, 100)));
        AddAffix(reg, "AFX_SPELL_DMG", AffixSlotKind.Prefix, "Runed", AffixScope.Global, ModifierType.DamageMultiplier, ModifierMode.Increased, "Spell", "SpellDamage", 420, ["Caster", "Wand", "Staff", "Jewelry"],
            Tiers((1, 0.08f, 0.14f), (15, 0.15f, 0.24f), (35, 0.25f, 0.36f), (60, 0.38f, 0.52f)));
        AddAffix(reg, "AFX_FIRE_DMG", AffixSlotKind.Prefix, "Cindered", AffixScope.Global, ModifierType.DamageAdded, ModifierMode.Added, "Fire", "AddedFire", 380, ["Weapon", "Jewelry", "Gloves"],
            Tiers((1, 3, 6), (15, 7, 11), (35, 12, 18), (60, 19, 26)));
        AddAffix(reg, "AFX_DOT_DMG", AffixSlotKind.Prefix, "Blighted", AffixScope.Global, ModifierType.DamageOverTime, ModifierMode.Increased, "All", "DoTIncrease", 360, ["Weapon", "Jewelry", "Gloves"],
            Tiers((1, 0.08f, 0.14f), (15, 0.15f, 0.22f), (35, 0.24f, 0.34f), (60, 0.36f, 0.48f)));
        AddAffix(reg, "AFX_BLOCK", AffixSlotKind.Prefix, "Bulwark", AffixScope.Global, ModifierType.BlockChance, ModifierMode.Added, "Shield", "BlockChance", 320, ["Shield", "OffHand"],
            Tiers((1, 3, 5), (15, 6, 8), (35, 9, 12), (60, 13, 16)));

        // 10 Suffixes
        AddAffix(reg, "AFX_STR", AffixSlotKind.Suffix, "of Brawn", AffixScope.Global, ModifierType.Strength, ModifierMode.Added, "Strength", "StrengthStat", 440, ["Strength", "Weapon", "Armour", "Jewelry"],
            Tiers((1, 5, 9), (15, 10, 16), (35, 17, 25), (60, 26, 36)));
        AddAffix(reg, "AFX_DEX", AffixSlotKind.Suffix, "of Agility", AffixScope.Global, ModifierType.Dexterity, ModifierMode.Added, "Dexterity", "DexterityStat", 440, ["Attack", "Armour", "Jewelry", "Weapon"],
            Tiers((1, 5, 9), (15, 10, 16), (35, 17, 25), (60, 26, 36)));
        AddAffix(reg, "AFX_INT", AffixSlotKind.Suffix, "of Insight", AffixScope.Global, ModifierType.Intelligence, ModifierMode.Added, "Intelligence", "IntStat", 440, ["Caster", "Armour", "Jewelry", "Weapon"],
            Tiers((1, 5, 9), (15, 10, 16), (35, 17, 25), (60, 26, 36)));
        AddAffix(reg, "AFX_FIRE_RES", AffixSlotKind.Suffix, "of the Hearth", AffixScope.Global, ModifierType.FireResistance, ModifierMode.Added, "Fire", "FireResist", 460, ["Defensive", "Armour", "Jewelry"],
            Tiers((1, 6, 10), (15, 11, 16), (35, 17, 23), (60, 24, 30)));
        AddAffix(reg, "AFX_COLD_RES", AffixSlotKind.Suffix, "of Frost", AffixScope.Global, ModifierType.ColdResistance, ModifierMode.Added, "Cold", "ColdResist", 460, ["Defensive", "Armour", "Jewelry"],
            Tiers((1, 6, 10), (15, 11, 16), (35, 17, 23), (60, 24, 30)));
        AddAffix(reg, "AFX_LIGHT_RES", AffixSlotKind.Suffix, "of Storms", AffixScope.Global, ModifierType.LightningResistance, ModifierMode.Added, "Lightning", "LightningResist", 460, ["Defensive", "Armour", "Jewelry"],
            Tiers((1, 6, 10), (15, 11, 16), (35, 17, 23), (60, 24, 30)));
        AddAffix(reg, "AFX_CHAOS_RES", AffixSlotKind.Suffix, "of Cleansing", AffixScope.Global, ModifierType.ChaosResistance, ModifierMode.Added, "Chaos", "ChaosResist", 360, ["Defensive", "Armour", "Jewelry"],
            Tiers((1, 5, 8), (15, 9, 13), (35, 14, 19), (60, 20, 26)));
        AddAffix(reg, "AFX_ATK_SPD", AffixSlotKind.Suffix, "of Alacrity", AffixScope.Local, ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", "AttackSpeed", 380, ["Weapon", "Gloves"],
            Tiers((1, 0.05f, 0.08f), (15, 0.09f, 0.13f), (35, 0.14f, 0.19f), (60, 0.20f, 0.26f)));
        AddAffix(reg, "AFX_CRIT_CHANCE", AffixSlotKind.Suffix, "of Precision", AffixScope.Global, ModifierType.CriticalChance, ModifierMode.Added, "All", "CritChance", 380, ["Weapon", "Jewelry", "Gloves"],
            Tiers((1, 2, 4), (15, 4, 6), (35, 6, 9), (60, 10, 14)));
        AddAffix(reg, "AFX_CRIT_MULT", AffixSlotKind.Suffix, "of Destruction", AffixScope.Global, ModifierType.CriticalMultiplier, ModifierMode.Added, "All", "CritMult", 340, ["Weapon", "Jewelry"],
            Tiers((1, 0.10f, 0.18f), (15, 0.20f, 0.30f), (35, 0.32f, 0.45f), (60, 0.48f, 0.65f)));

        // 6 Uniques (`UNI001-UNI006` matching `21` §8.9 exact names, bases & lore!)
        AddUnique(reg, "UNI001", "The Long Vigil", "BASE006", 20, "Boss", "B01",
            [
                Mod("UNI001_HP", ModifierType.Health, ModifierMode.Added, "Health", 80f),
                Mod("UNI001_BLK", ModifierType.BlockChance, ModifierMode.Added, "Shield", 18f),
                Mod("UNI001_RES", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 15f)
            ],
            "He has not set it down in nineteen years. It still holds a gate that no one is coming to — and it would rather you did.");

        AddUnique(reg, "UNI002", "Vestment of the Rapt", "BASE011", 18, "WorldDrop", "MON002",
            [
                Mod("UNI002_ES", ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", 65f),
                Mod("UNI002_FIRE", ModifierType.DamageMultiplier, ModifierMode.More, "Fire", 0.22f),
                Mod("UNI002_MANA", ModifierType.Mana, ModifierMode.Added, "Mana", 45f)
            ],
            "Stitched from the rapt's first shroud and washed in ash that will not settle. The Choir says it will be worn once more — and not by the dead.");

        AddUnique(reg, "UNI003", "Oathbound Greathelm", "BASE008", 16, "WorldDrop", "MON004",
            [
                Mod("UNI003_HP", ModifierType.Health, ModifierMode.Added, "Health", 70f),
                Mod("UNI003_EVA", ModifierType.Evasion, ModifierMode.Added, "Evasion", 120f)
            ],
            "The visor still locks. Inside, the plates have grown together where a face used to be — and the roster of the guard continues without him.");

        AddUnique(reg, "UNI004", "Hound-Tooth Dirk", "BASE004", 12, "WorldDrop", "MON003",
            [
                Mod("UNI004_DOT", ModifierType.DamageOverTime, ModifierMode.More, "Chaos", 0.25f),
                Mod("UNI004_ACID", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.35f),
                Mod("UNI004_CRIT", ModifierType.CriticalChance, ModifierMode.Added, "All", 8f)
            ],
            "Cut from a fang that kept growing after its owner died in the ash. It still wants to close on something; the wrist it lives on is the compromise.");

        AddUnique(reg, "UNI005", "Siren's Circuit", "BASE024", 15, "WorldDrop", "MON005",
            [
                Mod("UNI005_LIT", ModifierType.DamageMultiplier, ModifierMode.Increased, "Lightning", 0.30f),
                Mod("UNI005_CDR", ModifierType.CooldownReduction, ModifierMode.Reduced, "All", 0.12f)
            ],
            "Lifted from a battlement where the air never stopped shouting. It hums before storms, before blades, and once before a word you were about to say.");

        AddUnique(reg, "UNI006", "Signet of the Unremembered", "BASE023", 10, "WorldDrop", "MON001",
            [
                Mod("UNI006_ALL", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.20f),
                Mod("UNI006_STR", ModifierType.Strength, ModifierMode.Added, "Strength", 15f),
                Mod("UNI006_DEX", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 15f)
            ],
            "Pried from a hand that kept working after the man stopped. On the finger it fits, small tasks become the only tasks that matter — old orders, worn smooth.");
    }

    public static void PopulateMonstersWorldAndLore(ContentRegistry reg)
    {
        // 5 Slice Monsters (`08` A.5 / `15` §6 / `26` §19) + Slice Boss B01
        AddMonster(reg, "MON001", "Hollow Thrall", CombatantKind.NormalMonster, 60f, 8f, 1.0f, 3.0f, 12f, 25, 1, false, 0f, MonsterAiBehavior.Aggressive,
            [], [new MonsterSkillEntry { SkillId = "MS_THRALL_CLAW", Weight = 1.0f, MaxRangeMeters = 2.0f, WindupMs = 450, RecoveryMs = 300, CooldownSeconds = 1.2f, DamageScale = 1.0f }]);

        AddMonster(reg, "MON002", "Cinder Acolyte", CombatantKind.NormalMonster, 45f, 12f, 1.1f, 3.2f, 12f, 32, 1, true, 0.25f, MonsterAiBehavior.Ranged,
            ["SKL001"], [new MonsterSkillEntry { SkillId = "SKL001", Weight = 1.5f, MinRangeMeters = 2.5f, MaxRangeMeters = 12.0f, IdealRangeMeters = 8.0f, WindupMs = 500, RecoveryMs = 400, CooldownSeconds = 2.2f, DamageScale = 1.0f, DamageType = DamageType.Fire }],
            new Dictionary<DamageType, float> { [DamageType.Fire] = 25f });

        AddMonster(reg, "MON003", "Plague Hound", CombatantKind.NormalMonster, 80f, 10f, 1.35f, 4.5f, 14f, 38, 1, false, 0f, MonsterAiBehavior.Aggressive,
            [], [new MonsterSkillEntry { SkillId = "MS_HOUND_LUNGE", Weight = 1.2f, MaxRangeMeters = 5.0f, IdealRangeMeters = 3.0f, WindupMs = 450, RecoveryMs = 300, CooldownSeconds = 2.0f, DamageScale = 1.15f, DamageType = DamageType.Chaos }],
            new Dictionary<DamageType, float> { [DamageType.Acid] = 20f });

        AddMonster(reg, "MON004", "Bone Guard", CombatantKind.EliteMonster, 260f, 18f, 0.9f, 2.8f, 20f, 120, 4, false, 0f, MonsterAiBehavior.Defensive,
            ["SKL007"], [new MonsterSkillEntry { SkillId = "SKL007", Weight = 1.4f, MaxRangeMeters = 3.0f, IdealRangeMeters = 2.0f, WindupMs = 550, RecoveryMs = 400, CooldownSeconds = 3.0f, DamageScale = 1.35f, DamageType = DamageType.Physical }],
            new Dictionary<DamageType, float> { [DamageType.Physical] = 25f, [DamageType.Chaos] = 15f });

        AddMonster(reg, "MON005", "Storm Siren", CombatantKind.EliteMonster, 180f, 22f, 1.2f, 3.8f, 20f, 130, 4, false, 0f, MonsterAiBehavior.Ranged,
            ["SKL003"], [new MonsterSkillEntry { SkillId = "SKL003", Weight = 1.5f, MinRangeMeters = 3.0f, MaxRangeMeters = 14.0f, IdealRangeMeters = 9.0f, WindupMs = 500, RecoveryMs = 350, CooldownSeconds = 2.5f, DamageScale = 1.2f, DamageType = DamageType.Lightning }],
            new Dictionary<DamageType, float> { [DamageType.Lightning] = 35f });

        AddMonster(reg, "B01", "The Warlord", CombatantKind.Boss, 5000f, 100f, 1.1f, 3.4f, 20f, 1500, 20, false, 0f, MonsterAiBehavior.Boss,
            ["SKL005", "SKL009"],
            [
                new MonsterSkillEntry { SkillId = "B01_CLEAVE", Weight = 1.5f, MaxRangeMeters = 3.2f, IdealRangeMeters = 2.0f, WindupMs = 650, RecoveryMs = 450, CooldownSeconds = 2.0f, DamageScale = 1.0f, DamageType = DamageType.Physical, UnlockPhase = 1 },
                new MonsterSkillEntry { SkillId = "SKL005", Weight = 1.8f, MaxRangeMeters = 10.0f, IdealRangeMeters = 5.0f, WindupMs = 700, RecoveryMs = 500, CooldownSeconds = 4.5f, DamageScale = 0.8f, DamageType = DamageType.Fire, UnlockPhase = 2 },
                new MonsterSkillEntry { SkillId = "SKL009", Weight = 2.0f, MaxRangeMeters = 14.0f, IdealRangeMeters = 6.0f, WindupMs = 800, RecoveryMs = 600, CooldownSeconds = 6.0f, DamageScale = 1.0f, DamageType = DamageType.Chaos, UnlockPhase = 3 }
            ],
            new Dictionary<DamageType, float> { [DamageType.Physical] = 20f, [DamageType.Fire] = 30f, [DamageType.Cold] = 30f, [DamageType.Lightning] = 30f },
            phaseThresholds: [0.66f, 0.33f]);

        // Core Extension Bosses (`B02-B06`, `SB01-SB02`) registered in `CoreBossExtensions`
        RegisterCoreBoss(reg, "B02", "The High Cantor", 3200f, 75f, [0.50f]);
        RegisterCoreBoss(reg, "B03", "The Castellan", 4100f, 88f, [0.50f]);
        RegisterCoreBoss(reg, "B04", "Stillmere Watcher", 5600f, 110f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "B05", "Fen Leviathan", 6200f, 120f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "B06", "Caldera Remnant", 6800f, 130f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "SB01", "Unlit Gatekeeper", 8500f, 150f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "SB02", "Shard Echo Ilvara", 9200f, 165f, [0.66f, 0.33f]);

        // 10 Monster Mods (`MM01–MM10`, `15` §6.2)
        AddMonsterMod(reg, "MM01", "Armored", MonsterModScope.Defensive, 100, [Mod("MM01", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 20f)]);
        AddMonsterMod(reg, "MM02", "Vital", MonsterModScope.Defensive, 100, [Mod("MM02", ModifierType.Health, ModifierMode.Increased, "Health", 0.35f)]);
        AddMonsterMod(reg, "MM03", "Brutal", MonsterModScope.Offensive, 100, [Mod("MM03", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.25f)]);
        AddMonsterMod(reg, "MM04", "Hasted", MonsterModScope.Offensive, 100, [Mod("MM04", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.20f)]);
        AddMonsterMod(reg, "MM05", "Cinderburst", MonsterModScope.OnDeath, 80, [Mod("MM05", ModifierType.DamageMultiplier, ModifierMode.Increased, "Fire", 0.15f)]);
        AddMonsterMod(reg, "MM06", "Choir Aura", MonsterModScope.Aura, 80, [Mod("MM06", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 10f)]);
        AddMonsterMod(reg, "MM07", "Venomous", MonsterModScope.OnHit, 90, [Mod("MM07", ModifierType.DamageOverTime, ModifierMode.Increased, "Chaos", 0.20f)]);
        AddMonsterMod(reg, "MM08", "Unstoppable", MonsterModScope.ControlImmune, 70, [Mod("MM08", ModifierType.PhysicalResistance, ModifierMode.Added, "Physical", 25f)]);
        AddMonsterMod(reg, "MM09", "Deadly", MonsterModScope.Damage, 90, [Mod("MM09", ModifierType.CriticalChance, ModifierMode.Added, "All", 10f)]);
        AddMonsterMod(reg, "MM10", "Rift-Touched", MonsterModScope.Damage, 85, [Mod("MM10", ModifierType.DamageMultiplier, ModifierMode.Increased, "Chaos", 0.20f)]);

        // Spawn & Loot Tables (`16` §3.3, `18` §3.5)
        reg.LootTables["LTT_AR01"] = new LootTableData
        {
            Id = "LTT_AR01", Kind = "Spawn",
            Entries = [new("MON001", 80, 2, 4), new("MON002", 15, 1, 2), new("MON003", 5, 1, 2)]
        };
        reg.LootTables["LTT_AR02"] = new LootTableData
        {
            Id = "LTT_AR02", Kind = "Spawn",
            Entries = [new("MON001", 50, 2, 4), new("MON002", 25, 1, 2), new("MON003", 20, 1, 3), new("MON004", 5, 1, 1)]
        };
        reg.LootTables["LTT_AR03"] = new LootTableData
        {
            Id = "LTT_AR03", Kind = "Spawn",
            Entries = [new("MON001", 40, 2, 3), new("MON003", 25, 1, 2), new("MON005", 20, 1, 1), new("MON004", 15, 1, 1)]
        };

        reg.LootTables["LOT_AR01"] = new LootTableData { Id = "LOT_AR01", Kind = "Loot", BaseDropChance = 0.30f, Entries = [new("BASE001", 20), new("BASE003", 20), new("BASE007", 20), new("BASE010", 20), new("BASE023", 20)] };
        reg.LootTables["LOT_AR02"] = new LootTableData { Id = "LOT_AR02", Kind = "Loot", BaseDropChance = 0.38f, Entries = [new("BASE004", 20), new("BASE006", 20), new("BASE011", 20), new("BASE014", 20), new("BASE024", 20)] };
        reg.LootTables["LOT_AR03"] = new LootTableData
        {
            Id = "LOT_AR03", Kind = "Loot", BaseDropChance = 0.45f,
            Entries = [new("BASE002", 20), new("BASE005", 20), new("BASE012", 20), new("UNI001", 5), new("SKL005", 10), new("SUP011", 10)],
            BossGuarantees = new BossGuarantees(Unique: 1, Rare: 3, SkillGem: 1)
        };

        // 5 Slice Map Modifiers (`16` §4.2, MPD01-MPD05)
        AddMapMod(reg, "MPD01", "Empowered", MapModifierScope.Monster, ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.25f, 100);
        AddMapMod(reg, "MPD02", "Fortified", MapModifierScope.Monster, ModifierType.Health, ModifierMode.Increased, "Health", 0.40f, 100);
        AddMapMod(reg, "MPD03", "Resistant", MapModifierScope.Monster, ModifierType.AllElementalResistance, ModifierMode.Added, "All", 15f, 100);
        AddMapMod(reg, "MPD04", "Frail", MapModifierScope.Player, ModifierType.Health, ModifierMode.Reduced, "Health", 0.10f, 100);
        AddMapMod(reg, "MPD05", "Rewarding", MapModifierScope.Loot, ModifierType.DamageMultiplier, ModifierMode.More, "Loot", 1.50f, 100);

        // 6 Environmental Hazards (`22` §6.4: HZ_01-HZ_06)
        reg.Hazards["HZ_01"] = new HazardData { Id = "HZ_01", Name = "Ember Vent", AreaIds = ["AR05", "AR06", "AR09"], WindupSeconds = 0.70f, RadiusMeters = 3.0f, DamageType = DamageType.Fire, BaseDamage = 35f, StatusId = "STE001", StatusDurationSeconds = 4.0f };
        reg.Hazards["HZ_02"] = new HazardData { Id = "HZ_02", Name = "Black-Water Miasma", AreaIds = ["AR02", "AR07", "AR13"], WindupSeconds = 0.60f, RadiusMeters = 4.0f, DamageType = DamageType.Chaos, BaseDamage = 0f, TickDpsMaxEhpFraction = 0.03f, StatusId = "STE008", StatusDurationSeconds = 3.0f };
        reg.Hazards["HZ_03"] = new HazardData { Id = "HZ_03", Name = "Ward-Laser Pylon", AreaIds = ["AR03", "AR11"], WindupSeconds = 0.65f, RadiusMeters = 3.5f, DamageType = DamageType.Lightning, BaseDamage = 45f, StatusId = "STE006", StatusDurationSeconds = 2.0f };
        reg.Hazards["HZ_04"] = new HazardData { Id = "HZ_04", Name = "Still-Frost Patch", AreaIds = ["AR10"], WindupSeconds = 0.75f, RadiusMeters = 4.0f, DamageType = DamageType.Cold, BaseDamage = 30f, StatusId = "STE005", StatusDurationSeconds = 2.0f };
        reg.Hazards["HZ_05"] = new HazardData { Id = "HZ_05", Name = "Digesting Fen Pool", AreaIds = ["AR12"], WindupSeconds = 0.65f, RadiusMeters = 3.5f, DamageType = DamageType.Acid, BaseDamage = 25f, StatusId = "STE002", StatusDurationSeconds = 5.0f };
        reg.Hazards["HZ_06"] = new HazardData { Id = "HZ_06", Name = "Sundered Shear-Line", AreaIds = ["AR08", "AR14"], WindupSeconds = 0.70f, RadiusMeters = 2.0f, LineWidthMeters = 1.5f, DamageType = DamageType.Physical, BaseDamage = 50f, StatusId = "STE004", StatusDurationSeconds = 8.0f };

        // 3 Slice Areas (`16` §2 & `23` §11: AR01-AR03)
        reg.Maps["AR01"] = new MapData
        {
            Id = "AR01", Name = "loc.map.ar01.name", Kind = MapKind.Campaign, RecommendedLevel = 1,
            Tileset = "fields", Layout = MapLayoutKey.Linear, SizePreset = MapSizePreset.Small,
            SpawnBudget = 30, SpawnTableId = "LTT_AR01", LootTableId = "LOT_AR01",
            MapModifiersAllowed = false, MaxMapModifiers = 0, Exits = [new MapExitDef("AR02")],
            AchievementIds = ["ACH001", "ACH003"],
            SpawnPoints = [new Vector2(14, 0), new Vector2(24, 3), new Vector2(36, -2)],
            Checkpoints = [new Vector2(0, 0), new Vector2(28, 0)], VignetteKey = "vig.ar01", MotifKey = "motif.ash"
        };
        Loc.Register("loc.map.ar01.name", "Ashen Fields");

        reg.Maps["AR02"] = new MapData
        {
            Id = "AR02", Name = "loc.map.ar02.name", Kind = MapKind.Dungeon, RecommendedLevel = 8,
            Tileset = "crypt", Layout = MapLayoutKey.Rooms, SizePreset = MapSizePreset.Medium,
            SpawnBudget = 60, SpawnTableId = "LTT_AR02", LootTableId = "LOT_AR02",
            MapModifiersAllowed = true, MaxMapModifiers = 5, Exits = [new MapExitDef("AR03")],
            AchievementIds = ["ACH002", "ACH007"],
            SpawnPoints = [new Vector2(14, 2), new Vector2(26, -6), new Vector2(38, 5), new Vector2(50, 0)],
            Checkpoints = [new Vector2(0, 0), new Vector2(30, 0)], VignetteKey = "vig.ar02", MotifKey = "motif.rosters"
        };
        Loc.Register("loc.map.ar02.name", "Sunken Crypt");

        reg.Maps["AR03"] = new MapData
        {
            Id = "AR03", Name = "loc.map.ar03.name", Kind = MapKind.EndgameMap, RecommendedLevel = 20,
            Tileset = "keep", Layout = MapLayoutKey.ArenaSingle, SizePreset = MapSizePreset.Large,
            SpawnBudget = 80, SpawnTableId = "LTT_AR03", LootTableId = "LOT_AR03",
            MapModifiersAllowed = true, MaxMapModifiers = 5, MapModifiersApplyToBoss = true,
            BossId = "B01", EndgameTierBase = 20,
            Exits = [new MapExitDef("AR01", ExitGateType.BossAlive)],
            AchievementIds = ["ACH009", "ACH010", "ACH011"],
            SpawnPoints = [new Vector2(14, 0), new Vector2(24, 6), new Vector2(36, -6), new Vector2(54, 0)],
            Checkpoints = [new Vector2(0, 0), new Vector2(42, 0)], VignetteKey = "vig.ar03", MotifKey = "motif.gates"
        };
        Loc.Register("loc.map.ar03.name", "Warlord's Keep");

        // 3 Slice Acts (`23` §2.3 / §11: ACT01-ACT03)
        reg.Acts["ACT01"] = new ActData
        {
            Id = "ACT01", TitleKey = "loc.act.act01.title", Order = 1, AreaIds = ["AR01"],
            GateInType = ActGateType.None, CompletionType = ActCompletionType.ExitReached, CompletionRefId = "AR01",
            Unlocks = [new ActUnlockDef("Area", "AR02")], FlavorKey = "loc.act.act01.flavor"
        };
        Loc.Register("loc.act.act01.title", "Act I — The Ashfall");
        Loc.Register("loc.act.act01.flavor", "Nineteen years after the Veil tore, the furrows still smolder.");

        reg.Acts["ACT02"] = new ActData
        {
            Id = "ACT02", TitleKey = "loc.act.act02.title", Order = 2, AreaIds = ["AR02"],
            GateInType = ActGateType.ActCompleted, GateInRefId = "ACT01", CompletionType = ActCompletionType.ExitReached, CompletionRefId = "AR02",
            Unlocks = [new ActUnlockDef("Area", "AR03")], FlavorKey = "loc.act.act02.flavor"
        };
        Loc.Register("loc.act.act02.title", "Act II — Beneath the Waterline");
        Loc.Register("loc.act.act02.flavor", "The Bone Guard holds its rounds in black miasma.");

        reg.Acts["ACT03"] = new ActData
        {
            Id = "ACT03", TitleKey = "loc.act.act03.title", Order = 3, AreaIds = ["AR03"],
            GateInType = ActGateType.ActCompleted, GateInRefId = "ACT02", CompletionType = ActCompletionType.ExitReached, CompletionRefId = "AR03",
            Unlocks = [new ActUnlockDef("EndgameTier", "T1")], FlavorKey = "loc.act.act03.flavor"
        };
        Loc.Register("loc.act.act03.title", "Act III — The Bound Gate");
        Loc.Register("loc.act.act03.flavor", "Behind humming wards, the Warlord keeps watch for an enemy that never came.");

        // 12 Slice Achievements (`16` §7.2: ACH001-ACH012)
        AddAch(reg, "ACH001", "First Blood", "Slay your first monster in the Ashen Reach.", AchievementCategory.Combat, false, [new("MonsterKilled", 1)]);
        AddAch(reg, "ACH002", "Cleared Out", "Defeat 100 monsters across your expeditions.", AchievementCategory.Combat, false, [new("MonsterKilled", 100)]);
        AddAch(reg, "ACH003", "Untouchable", "Clear Ashen Fields without taking damage.", AchievementCategory.Combat, false, [new("AreaCleared", 1, "AR01")]);
        AddAch(reg, "ACH004", "Ascendant", "Reach Character Level 10.", AchievementCategory.Progression, false, [new("LevelReached", 10)]);
        AddAch(reg, "ACH005", "Capstone", "Reach maximum Level 80.", AchievementCategory.Progression, false, [new("LevelReached", 80)]);
        AddAch(reg, "ACH006", "Hoarder", "Hold 20 items in your inventory simultaneously.", AchievementCategory.Loot, false, [new("ItemFound", 20)]);
        AddAch(reg, "ACH007", "Gilded", "Discover your first Rare item.", AchievementCategory.Loot, false, [new("ItemFound", 1, "Rare")]);
        AddAch(reg, "ACH008", "Unique Taste", "Discover your first Unique relic.", AchievementCategory.Loot, false, [new("ItemFound", 1, "Unique")]);
        AddAch(reg, "ACH009", "Warlord Slayer", "Defeat The Warlord at any Endgame Tier.", AchievementCategory.Endgame, false, [new("BossKilled", 1, "B01")]);
        AddAch(reg, "ACH010", "Warlord Slayer (T4)", "Defeat The Warlord at Endgame Tier 4.", AchievementCategory.Endgame, false, [new("BossKilled", 1, "B01")]);
        AddAch(reg, "ACH011", "Modified", "Complete an area with 5 map modifiers active.", AchievementCategory.Endgame, false, [new("AreaCleared", 1, "", 5)]);
        AddAch(reg, "ACH012", "Specialist", "Allocate all 40 passive tree points.", AchievementCategory.Progression, false, [new("PassiveAllocated", 40)]);

        // 13 Slice W0 Lore Entries (`21` §8.1-§8.5: LRE001-LRE013, 100% Loc.Key backed!)
        AddLore(reg, "LRE001", LoreKind.Area, "Ashen Fields", "AreaEntered", "AR01", 60,
            "Where the first fire fell. The soil fused to glass beneath a sky of settling ash, and nothing green has grown since. The hollowed dead still walk the furrows, and the Ashen Choir moves among them unbothered — they call this ground holy.");
        AddLore(reg, "LRE002", LoreKind.Area, "Sunken Crypt", "AreaEntered", "AR02", 60,
            "Beneath the fields lies the old kingdom's bone-house, sealed when the Veil broke. Chaos seeped down the way water finds low ground. What rests here did not stay resting — the Bone Guard still walks its ancient rounds through water black with corruption.");
        AddLore(reg, "LRE003", LoreKind.Area, "Warlord's Keep", "AreaEntered", "AR03", 60,
            "The fortress that held the pass while the world burned behind it. Its gates have not opened since the evacuation ended. The banners still hang, the wards still hum, and something inside keeps watch for an enemy that never came.");
        AddLore(reg, "LRE004", LoreKind.Monster, "Hollow Thrall", "MonsterKilled", "MON001", 80,
            "The cheapest victims of the Sundering — fieldhands, soldiers, children who could not run fast enough. The fall hollowed them out, and something without will fills the shape they left behind. They work the ash fields still, endlessly, as if the harvest were real.");
        AddLore(reg, "LRE005", LoreKind.Monster, "Cinder Acolyte", "MonsterKilled", "MON002", 80,
            "Not every survivor broke. The mages who led the failed ritual walked out of the crater certain the Veil was meant to shatter — that the fire was a baptism the world had refused. They tend the ash, harvest the embers, and welcome each convert with flame.");
        AddLore(reg, "LRE006", LoreKind.Monster, "Plague Hound", "MonsterKilled", "MON003", 80,
            "Chaos does not corrupt only the dead. The hounds of the old hunt-kennels drank from the seeping dark and came out wrong — longer-limbed, many-jointed, screaming when they lunge. They travel in packs now, nose-down for living flesh.");
        AddLore(reg, "LRE007", LoreKind.Monster, "Bone Guard", "MonsterKilled", "MON004", 80,
            "The royal guard took its oath in life and never heard the king's release. It walks the crypt's rounds in silence, plate furred with grave-moss, shield locked. It does not see you at all — you are simply not on the roster permitted to pass.");
        AddLore(reg, "LRE008", LoreKind.Monster, "Storm Siren", "MonsterKilled", "MON005", 80,
            "Bound to the keep's battlements by a command none can recall giving, the sirens circle and keel. Lightning walks their fingers; their scream splits stone. They are the Warlord's wards made manifest — proof that the banners still fly.");
        AddLore(reg, "LRE009", LoreKind.Boss, "The Warlord", "BossAggro", "B01", 55,
            "He held the pass so the world could run. When the run ended, he was still holding. The shard in his chest keeps his body at its post and his mind somewhere kinder. He does not want to kill you; he needs you to stop reaching for his gates.",
            introLine: "The gate holds. Turn back, traveler — none may pass before relief arrives.");
        AddLore(reg, "LRE010", LoreKind.Faction, "Ashen Choir", "Manual", "ACT01", 80,
            "Born from the order that broke the Veil, the Choir does not mourn the Sundering — it celebrates it. Under the High Cantor, its ranks sing the ash down and harvest embers for a second baptism.");
        AddLore(reg, "LRE011", LoreKind.Faction, "The Wardens", "Manual", "ACT02", 80,
            "The army that held the pass with the Warlord keeps the northern marches: rosters, maps, and Captain Rook's account of the night the shard was bound.");
        AddLore(reg, "LRE012", LoreKind.Faction, "The Bound", "Manual", "ACT03", 80,
            "Not a people but a pattern: the Warlord, his garrison, and the wards that outlived them, all moving to broken orders from nineteen years ago.");
        AddLore(reg, "LRE013", LoreKind.LoreFragment, "Fallglass Shards", "Manual", "SKL001", 80,
            "When the Veil broke, its heat fused the Reach into glass — and the glass drank the planes as it cooled. Hold a shard to the light and the pattern presses into your palm: that is an invocation.");
    }

    private static void AddBase(
        ContentRegistry reg, string id, string enName, ItemSlot slot, ItemClass itemClass, WeaponHands hands,
        float minDmg, float maxDmg, float aps, float crit, float range, int armour, int evasion, int es,
        int reqLvl, int reqStr, int reqDex, int reqInt, int w, int h,
        IReadOnlyList<Modifier> implicits, IReadOnlyList<string> tags)
    {
        string key = $"loc.base.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.BaseItems[id] = new BaseItemData
        {
            Id = id, Name = key, Slot = slot, ItemClass = itemClass, Hands = hands,
            MinDamage = minDmg, MaxDamage = maxDmg, AttackSpeed = aps, CritChance = crit, RangeMeters = range,
            Armour = armour, Evasion = evasion, EnergyShield = es,
            RequiredLevel = reqLvl, RequiredStrength = reqStr, RequiredDexterity = reqDex, RequiredIntelligence = reqInt,
            Width = w, Height = h, ImplicitModifiers = implicits, AffixTags = tags
        };
    }

    private static AffixTierData[] Tiers(
        (int ilvl, float min, float max) t4,
        (int ilvl, float min, float max) t3,
        (int ilvl, float min, float max) t2,
        (int ilvl, float min, float max) t1)
        => [new(t4.ilvl, t4.min, t4.max, 4), new(t3.ilvl, t3.min, t3.max, 3), new(t2.ilvl, t2.min, t2.max, 2), new(t1.ilvl, t1.min, t1.max, 1)];

    private static void AddAffix(
        ContentRegistry reg, string id, AffixSlotKind slot, string enDisplay, AffixScope scope,
        ModifierType modType, ModifierMode modMode, string appliesTo, string statGroup, int weight,
        IReadOnlyList<string> tags, AffixTierData[] tiers)
    {
        string key = $"loc.afx.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enDisplay);
        reg.Affixes[id] = new AffixData
        {
            Id = id, Slot = slot, DisplayName = key, Scope = scope,
            ModifierTemplate = new Modifier { Id = id, Type = modType, Mode = modMode, AppliesTo = appliesTo },
            Tiers = tiers, Weight = weight, Tags = tags, StatGroup = statGroup
        };
    }

    private static void AddUnique(
        ContentRegistry reg, string id, string enName, string baseItemId, int reqIlvl,
        string dropKind, string dropRefId, IReadOnlyList<Modifier> effects, string enFlavor)
    {
        string nKey = $"loc.uni.{id.ToLowerInvariant()}.name";
        string fKey = $"loc.uni.{id.ToLowerInvariant()}.flavor";
        Loc.Register(nKey, enName);
        Loc.Register(fKey, enFlavor);
        reg.UniqueItems[id] = new UniqueItemData
        {
            Id = id, Name = nKey, BaseItemId = baseItemId, RequiredItemLevel = reqIlvl,
            DropRestrictionKind = dropKind, DropRestrictionRefId = dropRefId,
            UniqueEffects = effects, FlavorText = fKey
        };
    }

    private static void AddMonster(
        ContentRegistry reg, string id, string enName, CombatantKind kind, float hp, float baseDmg, float aps,
        float speed, float aggro, long xp, int cost, bool canFlee, float retreatThresh, MonsterAiBehavior ai,
        IReadOnlyList<string> skillIds, IReadOnlyList<MonsterSkillEntry> skillEntries,
        IReadOnlyDictionary<DamageType, float>? resistances = null, IReadOnlyList<float>? phaseThresholds = null)
    {
        string key = $"loc.mon.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.Monsters[id] = new MonsterData
        {
            Id = id, Name = key, Kind = kind, MaxHealth = hp, BaseDamage = baseDmg, AttackSpeed = aps,
            BaseResistances = resistances ?? new Dictionary<DamageType, float>(),
            MoveSpeedMeters = speed, AggroRadiusMeters = aggro, LeashRadiusMeters = 30f,
            ExperienceReward = xp, SpawnCost = cost, CanFlee = canFlee, RetreatThreshold = retreatThresh,
            AiBehavior = ai, SkillIds = skillIds, SkillEntries = skillEntries,
            PhaseThresholds = phaseThresholds ?? []
        };
    }

    private static void RegisterCoreBoss(ContentRegistry reg, string id, string enName, float hp, float dmg, IReadOnlyList<float> thresholds)
    {
        string key = $"loc.mon.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.CoreBossExtensions[id] = new MonsterData
        {
            Id = id, Name = key, Kind = CombatantKind.Boss, MaxHealth = hp, BaseDamage = dmg, AttackSpeed = 1.15f,
            MoveSpeedMeters = 3.5f, AggroRadiusMeters = 20f, LeashRadiusMeters = 30f, ExperienceReward = 2000, SpawnCost = 20,
            AiBehavior = MonsterAiBehavior.Boss,
            SkillEntries = [new MonsterSkillEntry { SkillId = $"{id}_STRIKE", Weight = 1.0f, MaxRangeMeters = 4.0f, WindupMs = 650, RecoveryMs = 450, CooldownSeconds = 2.5f }],
            PhaseThresholds = thresholds
        };
    }

    private static void AddMonsterMod(ContentRegistry reg, string id, string enName, MonsterModScope scope, int weight, IReadOnlyList<Modifier> mods)
    {
        string key = $"loc.mm.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.MonsterMods[id] = new MonsterModData { Id = id, Name = key, Scope = scope, Weight = weight, Modifiers = mods };
    }

    private static void AddMapMod(ContentRegistry reg, string id, string enName, MapModifierScope scope, ModifierType type, ModifierMode mode, string appliesTo, float value, int weight)
    {
        string key = $"loc.mpd.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.MapModifiers[id] = new MapModifierData
        {
            Id = id, NameKey = key, Scope = scope, Weight = weight,
            Modifier = new Modifier { Id = id, Type = type, Mode = mode, AppliesTo = appliesTo, Value = value }
        };
    }

    private static void AddAch(ContentRegistry reg, string id, string enName, string enDesc, AchievementCategory cat, bool hidden, IReadOnlyList<AchievementRequirement> reqs)
    {
        string nKey = $"loc.ach.{id.ToLowerInvariant()}.name";
        string dKey = $"loc.ach.{id.ToLowerInvariant()}.desc";
        string rKey = $"loc.ach.{id.ToLowerInvariant()}.reward";
        Loc.Register(nKey, enName);
        Loc.Register(dKey, enDesc);
        Loc.Register(rKey, $"Title: {enName}");
        reg.Achievements[id] = new AchievementData
        {
            Id = id, NameKey = nKey, DescriptionKey = dKey, Category = cat, Hidden = hidden,
            Requirements = reqs, RewardTextKey = rKey
        };
    }

    private static void AddLore(ContentRegistry reg, string id, LoreKind kind, string enName, string unlockEvent, string refId, int maxWords, string enBody, string introLine = "")
    {
        string nKey = $"loc.lore.{id.ToLowerInvariant()}.name";
        string bKey = $"loc.lore.{id.ToLowerInvariant()}.body";
        string iKey = string.IsNullOrEmpty(introLine) ? "" : $"loc.lore.{id.ToLowerInvariant()}.intro";
        Loc.Register(nKey, enName);
        Loc.Register(bKey, enBody);
        if (!string.IsNullOrEmpty(iKey)) Loc.Register(iKey, introLine);

        reg.LoreEntries[id] = new LoreEntryData
        {
            Id = id, Kind = kind, Name = nKey, BodyKey = bKey, IntroKey = iKey,
            UnlockEvent = unlockEvent, UnlockRefId = refId, MaxWords = maxWords
        };
    }

    private static Modifier Mod(string id, ModifierType type, ModifierMode mode, string appliesTo, float value)
        => new() { Id = id, Type = type, Mode = mode, AppliesTo = appliesTo, Value = value };
}
