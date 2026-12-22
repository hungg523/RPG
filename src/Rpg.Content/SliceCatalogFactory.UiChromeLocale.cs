using Rpg.Core.Common;

namespace Rpg.Content;

public static partial class SliceCatalogFactory
{
    private static void RegisterUiChromeStrings()
    {
        (string Key, string En)[] pairs =
        [
            ("loc.ui.main.new_expedition", "NEW EXPEDITION & STARTER CLASS"),
            ("loc.ui.main.archives", "ASHWALKER ARCHIVES (3 MANUAL + AUTOSAVE)"),
            ("loc.ui.main.start_lv1", "Start Lv.1 Intro (AR01 -> Hub -> Act I)"),
            ("loc.ui.main.start_sandbox", "Start Lv.24 Sandbox Preview"),
            ("loc.ui.hud.vitals", "VITALS"),
            ("loc.ui.hud.quest_header", "EXPEDITION OBJECTIVES"),
            ("loc.ui.inv.paperdoll", "PAPER-DOLL EQUIPMENT (10 SLOTS) — SET I / II"),
            ("loc.ui.inv.satchel", "CARAVAN SATCHEL & STASH GRID (12 x 8)"),
            ("loc.ui.skills.mastery", "MASTERY THERMOMETER"),
            ("loc.ui.skills.roster", "ACTIVE SKILLS ROSTER (SKL001–SKL010)"),
            ("loc.ui.skills.supports", "SUPPORT GEMS (SUP001–SUP012 COMPATIBILITY MATRIX)"),
            ("loc.ui.skills.fishbone", "DEEP FISHBONE SPECIALIZATION (10 NODES / CORE SKILL)"),
            ("loc.ui.skills.gem_sockets", "EQUIPPED ITEM GEM SOCKETS (CMP001–CMP008)"),
            ("loc.ui.map.route_header", "WAYGATE & RESONANCE EXPEDITION ROUTE"),
            ("loc.ui.map.tier_header", "RESONANCE DIAL & CORRUPTION TIERS"),
            ("loc.ui.map.affix_header", "INSCRIBED MAP AFFIXES"),
            ("loc.ui.map.lore_header", "ASHWALKER CHRONICLE")
        ];

        foreach (var (key, en) in pairs)
        {
            Loc.Register(key, en);
        }
    }
}
