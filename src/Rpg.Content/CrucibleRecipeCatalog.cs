using Rpg.Core.Items;

namespace Rpg.Content;

/// <summary>
/// Canonical Ash Crucible experimentation and blueprint recipes mapped to CMP001-CMP008.
/// </summary>
public static class CrucibleRecipeCatalog
{
    public static IReadOnlyList<CraftingRecipeDef> AllRecipes { get; } =
    [
        new("BP_CMP001", "CMP001", ["MAT_IRONSHARD", "MAT_FALLGLASSDUST"], RequiredMasteryRank: 0),
        new("BP_CMP002", "CMP002", ["MAT_IRONSHARD", "MAT_ASHHIDE"], RequiredMasteryRank: 0),
        new("BP_CMP003", "CMP003", ["MAT_ASHHIDE", "MAT_VOIDESSENCE"], RequiredMasteryRank: 0),
        new("BP_CMP004", "CMP004", ["MAT_FALLGLASSDUST", "MAT_FALLGLASSDUST"], RequiredMasteryRank: 0),
        new("BP_CMP005", "CMP005", ["MAT_IRONSHARD", "MAT_IRONSHARD", "MAT_ASHHIDE"], RequiredMasteryRank: 1),
        new("BP_CMP006", "CMP006", ["MAT_FALLGLASSDUST", "MAT_FALLGLASSDUST", "MAT_VOIDESSENCE"], RequiredMasteryRank: 1),
        new("BP_CMP007", "CMP007", ["MAT_IRONSHARD", "MAT_FALLGLASSDUST", "MAT_VOIDESSENCE", "MAT_VOIDESSENCE"], RequiredMasteryRank: 2),
        new("BP_CMP008", "CMP008", ["MAT_ASHHIDE", "MAT_ASHHIDE", "MAT_VOIDESSENCE", "MAT_VOIDESSENCE"], RequiredMasteryRank: 2)
    ];

    public static CraftingRecipeDef? FindByBlueprintId(string? blueprintId)
    {
        if (string.IsNullOrWhiteSpace(blueprintId)) return null;
        return AllRecipes.FirstOrDefault(r => string.Equals(r.BlueprintId, blueprintId, StringComparison.OrdinalIgnoreCase));
    }

    public static MaterialFamily GetPrimaryFamily(CraftingRecipeDef recipe)
    {
        string? first = recipe.RequiredMaterials.FirstOrDefault();
        return first switch
        {
            "MAT_ASHHIDE" => MaterialFamily.AshHide,
            "MAT_FALLGLASSDUST" => MaterialFamily.FallglassDust,
            "MAT_VOIDESSENCE" => MaterialFamily.VoidEssence,
            _ => MaterialFamily.IronShard
        };
    }
}
