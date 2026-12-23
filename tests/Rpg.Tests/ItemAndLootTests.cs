using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class ItemAndLootTests
{
    [Fact]
    public void I1_I3_CommonMagicAndRareEnforceCanonicalAffixCountsTiersAndDistinctStatGroups()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var affixes = catalog.Affixes.Values.ToList();
        var sword = catalog.BaseItems["BASE003"];
        var armor = catalog.BaseItems["BASE012"];
        var rng = new SeededRng(404);

        for (int i = 0; i < 200; i++)
        {
            var common = AffixAndLootGenerator.GenerateItem(sword, ItemRarity.Common, 1, affixes, rng);
            Assert.Equal(2, common.Prefixes.Count);
            Assert.Single(common.Suffixes);
            Assert.All(common.Prefixes.Concat(common.Suffixes), a => Assert.Equal(4, a.TierNumber));
            Assert.Equal(Loc.Key(sword.Name), common.DisplayName); // D-I02 Common plain base name

            var magic = AffixAndLootGenerator.GenerateItem(armor, ItemRarity.Magic, 25, affixes, rng);
            Assert.Equal(3, magic.Prefixes.Count);
            Assert.Single(magic.Suffixes);
            Assert.All(magic.Prefixes.Concat(magic.Suffixes), a => Assert.InRange(a.TierNumber, 3, 4));

            var rare = AffixAndLootGenerator.GenerateItem(armor, ItemRarity.Rare, 75, affixes, rng);
            Assert.Equal(2, rare.Prefixes.Count);
            Assert.Equal(2, rare.Suffixes.Count);
            Assert.All(rare.Prefixes.Concat(rare.Suffixes), a => Assert.InRange(a.TierNumber, 1, 2));

            // Strict statGroup exclusivity per item (`14` §3.1)
            var groups = rare.Prefixes.Concat(rare.Suffixes).Select(a => catalog.Affixes[a.AffixId].StatGroup).ToList();
            Assert.Equal(groups.Count, groups.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void I4_I8_LocalVsGlobalAffixesTwoHandEvictionQuiverAndInventoryOverflow()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var player = new Combatant("EquipTester", CombatantKind.Player, 40)
        {
            Attributes = new AttributeSet(60, 60, 60)
        };
        player.RecomputeStats();
        var equip = new EquipmentManager();

        // Equip 1H shield then 2H staff -> OffHand shield automatically evicted
        var shield = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE006"], ItemRarity.Common, 10, catalog.Affixes.Values.ToList(), new SeededRng(1));
        var staff = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE002"], ItemRarity.Common, 10, catalog.Affixes.Values.ToList(), new SeededRng(2));
        Assert.True(equip.TryEquip(shield, player).Success);
        var staffRes = equip.TryEquip(staff, player);
        Assert.True(staffRes.Success);
        Assert.NotNull(staffRes.DisplacedItem);
        Assert.Null(equip.GetEquipped(ItemSlot.OffHand));

        // Quiver blocked without Bow (`14` §5.2)
        var quiver = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE028"], ItemRarity.Common, 10, catalog.Affixes.Values.ToList(), new SeededRng(3));
        Assert.False(equip.TryEquip(quiver, player).Success);

        var bow = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE005"], ItemRarity.Common, 10, catalog.Affixes.Values.ToList(), new SeededRng(4));
        Assert.True(equip.TryEquip(bow, player).Success);
        Assert.True(equip.TryEquip(quiver, player).Success);

        // Local affix scales weapon damage without inflating global character modifiers (`14` §1.4)
        var localSword = new ItemInstance { BaseItem = catalog.BaseItems["BASE003"], Rarity = ItemRarity.Magic };
        localSword.Prefixes.Add(new RolledAffixInstance(
            "AFX_FLAT_PHYS", "Jagged", AffixSlotKind.Prefix, AffixScope.Local, 1,
            new Core.Modifiers.Modifier { Id = "M1", Type = ModifierType.DamageAdded, Mode = ModifierMode.Added, AppliesTo = "Physical", Value = 20f }));
        Assert.Equal(34f, localSword.GetResolvedLocalStats().MinDmg, 1);
        Assert.DoesNotContain(localSword.GetCharacterModifiers(), m => m.Id == "M1");

        // Local armor affixes (ES/Evasion) flow through resolved item stats, and armour syncs to Combatant.BaseArmour
        var wardedChest = new ItemInstance { BaseItem = catalog.BaseItems["BASE012"], Rarity = ItemRarity.Magic };
        wardedChest.Prefixes.Add(new RolledAffixInstance(
            "AFX_FLAT_ES", "Warded", AffixSlotKind.Prefix, AffixScope.Local, 1,
            new Core.Modifiers.Modifier { Id = "LOC_ES", Type = ModifierType.EnergyShield, Mode = ModifierMode.Added, AppliesTo = "EnergyShield", Value = 20f }));
        wardedChest.Prefixes.Add(new RolledAffixInstance(
            "AFX_FLAT_EVA", "Fleet", AffixSlotKind.Prefix, AffixScope.Local, 1,
            new Core.Modifiers.Modifier { Id = "LOC_EVA", Type = ModifierType.Evasion, Mode = ModifierMode.Added, AppliesTo = "Evasion", Value = 35f }));
        var resolvedChest = wardedChest.GetResolvedLocalStats();
        Assert.Contains(wardedChest.GetCharacterModifiers(), m => m.Type == ModifierType.EnergyShield && m.Value == resolvedChest.EnergyShield);
        Assert.Contains(wardedChest.GetCharacterModifiers(), m => m.Type == ModifierType.Evasion && m.Value == resolvedChest.Evasion);

        var armourEquip = new EquipmentManager();
        var wearer = new Combatant("ArmourWearer", CombatantKind.Player, 30) { Attributes = new AttributeSet(60, 60, 60) };
        wearer.RecomputeStats();
        Assert.True(armourEquip.TryEquip(wardedChest, wearer).Success);
        Assert.Equal(resolvedChest.Armour, wearer.BaseArmour);
        Assert.Equal(resolvedChest.Armour, wearer.Derived.Armour);

        // U4: 12x8 grid overflow never drops items silently
        var grid = new InventoryGrid();
        int placed = 0;
        for (int i = 0; i < 60; i++)
        {
            var gItem = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE012"], ItemRarity.Common, 1, catalog.Affixes.Values.ToList(), new SeededRng((ulong)(100 + i)));
            if (grid.TryAddItem(gItem)) placed++;
        }
        Assert.True(placed > 0);
        Assert.True(grid.OverflowItems.Count > 0);
    }

    [Fact]
    public void I9_I12_U1_BossGuaranteesDeterminismAndTooltipCompareColors()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var bases = catalog.BaseItems.Values.ToList();
        var affixes = catalog.Affixes.Values.ToList();
        var uniques = catalog.UniqueItems.Values.ToList();
        var gems = catalog.Skills.Keys.Concat(catalog.Supports.Keys).ToList();

        var drop1 = AffixAndLootGenerator.GenerateBossDrops("B01", 20, bases, affixes, uniques, gems, new SeededRng(777));
        var drop2 = AffixAndLootGenerator.GenerateBossDrops("B01", 20, bases, affixes, uniques, gems, new SeededRng(777));

        // D-N05: 1 Unique + 3 Rare + 1 Gem, zero currency, strictly deterministic (`I12`)
        Assert.Equal(4, drop1.Items.Count);
        Assert.Equal(1, drop1.Items.Count(i => i.Rarity == ItemRarity.Unique));
        Assert.Equal(3, drop1.Items.Count(i => i.Rarity == ItemRarity.Rare));
        Assert.Single(drop1.DroppedGemIds);
        Assert.Equal(drop1.Items.Select(i => i.DisplayName), drop2.Items.Select(i => i.DisplayName));

        // U1 Tooltip colors & Compare diff
        var player = new Combatant("TooltipHero", CombatantKind.Player, 20);
        var weak = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE001"], ItemRarity.Common, 1, affixes, new SeededRng(10));
        var strong = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE001"], ItemRarity.Rare, 50, affixes, new SeededRng(20));
        var tt = TooltipBuilder.BuildItemTooltip(strong, weak, player, catalog.Affixes);
        Assert.Equal("[Rare]", tt.RarityTag);
        Assert.NotEmpty(tt.Lines);
        Assert.DoesNotContain(tt.Lines, l => l.Text.Contains("[T", StringComparison.Ordinal) || l.Text.Contains("[Added]", StringComparison.Ordinal));
        Assert.Contains(tt.Lines, l => l.Section == "Explicit" && l.Tier.HasValue && !string.IsNullOrEmpty(l.AffixSlot) && !string.IsNullOrEmpty(l.RollRange));
        Assert.Contains(tt.Lines, l => l.Section == "Requirement" && !l.Text.Contains(" 0 ", StringComparison.Ordinal) && !l.Text.EndsWith(" 0", StringComparison.Ordinal));
        Assert.Contains(tt.CompareDiffLines, l => l.Text.Contains("Weapon DPS", StringComparison.Ordinal));
    }
}
