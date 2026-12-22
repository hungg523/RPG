using Rpg.Core.Common;
using Rpg.Core.Items;
using Xunit;

namespace Rpg.Tests;

public sealed class ComponentCraftingWorkbenchTests
{
    [Fact]
    public void SalvageScalesByRarityAndMasteryCapsAtOnePointTwoFive()
    {
        var tracker = new MaterialMasteryTracker();
        tracker.AddXp(MaterialFamily.IronShard, 10_000);
        Assert.Equal(1.25f, tracker.GetYieldMultiplier(MaterialFamily.IronShard));
        var common = ComponentCraftingWorkbench.SalvageItem(Item(ItemRarity.Common), tracker, new SeededRng(1));
        var magic = ComponentCraftingWorkbench.SalvageItem(Item(ItemRarity.Magic), null, new SeededRng(1));
        var rare = ComponentCraftingWorkbench.SalvageItem(Item(ItemRarity.Rare), null, new SeededRng(1));
        var unique = ComponentCraftingWorkbench.SalvageItem(Item(ItemRarity.Unique), null, new SeededRng(1));
        Assert.InRange(common.YieldedMaterials["MAT_IRONSHARD"], 1, 3);
        Assert.InRange(magic.YieldedMaterials["MAT_IRONSHARD"], 2, 3);
        Assert.InRange(rare.YieldedMaterials["MAT_IRONSHARD"], 3, 5);
        Assert.InRange(unique.YieldedMaterials["MAT_IRONSHARD"], 5, 8);
        Assert.Equal(10, common.MasteryXpGained);
        Assert.Equal(20, magic.MasteryXpGained);
        Assert.Equal(40, rare.MasteryXpGained);
        Assert.Equal(80, unique.MasteryXpGained);
    }

    [Fact]
    public void CrucibleFindsOrderIndependentRecipeAndReportsPartialAndByproduct()
    {
        var recipes = new[] { new CraftingRecipeDef("BP_TEST", "COMP_TEST", new[] { "MAT_A", "MAT_B", "MAT_A" }) };
        var unlocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var exact = ComponentCraftingWorkbench.ExperimentInCrucible(new[] { "mat_b", "MAT_A", "mat_a" }, recipes, unlocked, new SeededRng(2));
        Assert.Equal(CrucibleOutcomeKind.BlueprintDiscovered, exact.Outcome);
        Assert.Equal("COMP_TEST", exact.ProducedMaterialOrComponentId);
        Assert.Contains("BP_TEST", unlocked);

        var partial = ComponentCraftingWorkbench.ExperimentInCrucible(new[] { "MAT_A", "MAT_A", "MAT_X" }, recipes, unlocked, new SeededRng(3));
        Assert.Equal(CrucibleOutcomeKind.PartialClue, partial.Outcome);
        Assert.Equal(2, partial.MatchedMaterials);

        var fallback = ComponentCraftingWorkbench.ExperimentInCrucible(new[] { "MAT_X" }, recipes, unlocked, new SeededRng(4));
        Assert.Equal(CrucibleOutcomeKind.ByproductSalvaged, fallback.Outcome);
        Assert.Equal(ComponentCraftingWorkbench.ByproductMaterialId, fallback.ProducedMaterialOrComponentId);
    }

    [Fact]
    public void MasteryXpExportsRestoresAndClampsNegativeValues()
    {
        var tracker = new MaterialMasteryTracker();
        tracker.AddXp(MaterialFamily.AshHide, 245);
        var restored = new MaterialMasteryTracker();
        restored.RestoreXp(tracker.ExportXp());
        Assert.Equal(245, restored.GetXp(MaterialFamily.AshHide));
        restored.RestoreXp(new Dictionary<string, int> { ["IronShard"] = -7, ["VoidEssence"] = 32 });
        Assert.Equal(0, restored.GetXp(MaterialFamily.IronShard));
        Assert.Equal(32, restored.GetXp(MaterialFamily.VoidEssence));
    }

    private static ItemInstance Item(ItemRarity rarity) => new()
    {
        BaseItem = new BaseItemData { Slot = ItemSlot.MainHand },
        Rarity = rarity
    };
}
