using Rpg.Core.Common;

namespace Rpg.Content;

/// <summary>
/// Builds the authoritative Vertical Slice + Core data catalog (`07` App. A, `12` §4.5, `14` §7, `15` §6–§7, `16`/`21`/`22`/`23`).
/// </summary>
public static partial class SliceCatalogFactory
{
    public static ContentRegistry CreateSliceCatalog()
    {
        var reg = new ContentRegistry();
        SliceCatalogSkillsAndPassives.PopulateStatusesAndTriggers(reg);
        SliceCatalogSkillsAndPassives.PopulateSkillsAndSupports(reg);
        SliceCatalogSkillsAndPassives.PopulatePassiveTree(reg);
        SliceCatalogItemsAndWorld.PopulateItems(reg);
        SliceCatalogItemsAndWorld.PopulateMonstersWorldAndLore(reg);
        SliceCatalogItemsAndWorld.PopulateCoreMaps(reg);
        CatalogExtensionFactory.PopulateCatalogExtensions(reg);
        RegisterVietnameseStrings();
        RegisterVietnameseWorldAndLoreStrings();
        RegisterUiChromeStrings();
        return reg;
    }
}
