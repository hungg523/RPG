using Rpg.Core.Common;

namespace Rpg.Content;

/// <summary>
/// Builds the authoritative Vertical Slice + Core data catalog (`07` App. A, `12` §4.5, `14` §7, `15` §6–§7, `16`/`21`/`22`/`23`).
/// </summary>
public static class SliceCatalogFactory
{
    public static ContentRegistry CreateSliceCatalog()
    {
        var reg = new ContentRegistry();
        SliceCatalogSkillsAndPassives.PopulateStatusesAndTriggers(reg);
        SliceCatalogSkillsAndPassives.PopulateSkillsAndSupports(reg);
        SliceCatalogSkillsAndPassives.PopulatePassiveTree(reg);
        SliceCatalogItemsAndWorld.PopulateItems(reg);
        SliceCatalogItemsAndWorld.PopulateMonstersWorldAndLore(reg);
        RegisterVietnameseStrings();
        return reg;
    }

    private static void RegisterVietnameseStrings()
    {
        Loc.RegisterLocaleRange("vi", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Active Skills
            ["loc.skill.skl001.name"] = "Hỏa Cầu",
            ["loc.skill.skl002.name"] = "Băng Vòng",
            ["loc.skill.skl003.name"] = "Lôi Tiễn",
            ["loc.skill.skl004.name"] = "Độc Vụ",
            ["loc.skill.skl005.name"] = "Mưa Tro Tàn",
            ["loc.skill.skl006.name"] = "Lôi Tiên Quất",
            ["loc.skill.skl007.name"] = "Hàn Băng Kết",
            ["loc.skill.skl008.name"] = "Phun Toan",
            ["loc.skill.skl009.name"] = "Sóng Hỗn Mang",
            ["loc.skill.skl010.name"] = "Xoáy Năng Lượng",

            // Supports
            ["loc.support.sup001.name"] = "Tăng Sát Thương",
            ["loc.support.sup002.name"] = "Tăng Sát Thương Hỏa",
            ["loc.support.sup003.name"] = "Tăng Sát Thương Băng",
            ["loc.support.sup004.name"] = "Tăng Sát Thương Lôi",
            ["loc.support.sup005.name"] = "Tăng Sát Thương Toan",
            ["loc.support.sup006.name"] = "Tăng Sát Thương Hỗn Mang",
            ["loc.support.sup007.name"] = "Tăng Bội Số Chí Mạng",
            ["loc.support.sup008.name"] = "Tăng Tỷ Lệ Chí Mạng",
            ["loc.support.sup009.name"] = "Giảm Hồi Chiêu",
            ["loc.support.sup010.name"] = "Giảm Tiêu Hao Mana",
            ["loc.support.sup011.name"] = "Mở Rộng Vùng Ảnh Hưởng",
            ["loc.support.sup012.name"] = "Xuyên Kháng Kẻ Địch",

            // Areas, Acts & Monsters
            ["loc.map.ar01.name"] = "Cánh Đồng Tro Tàn",
            ["loc.map.ar02.name"] = "Hầm Mộ Ngập Nước",
            ["loc.map.ar03.name"] = "Thành Lũy Lãnh Chúa",
            ["loc.map.ar04.name"] = "Thánh Đường Lò Sưởi",
            ["loc.act.act01.title"] = "Hồi I — Trận Mưa Tro",
            ["loc.act.act02.title"] = "Hồi II — Dưới Mực Nước",
            ["loc.act.act03.title"] = "Hồi III — Cánh Cổng Bị Trói",
            ["loc.mon.mon001.name"] = "Xác Hồn Rỗng",
            ["loc.mon.mon002.name"] = "Tu Sĩ Tro Tàn",
            ["loc.mon.mon003.name"] = "Chó Săn Dịch Hạch",
            ["loc.mon.mon004.name"] = "Vệ Binh Xương",
            ["loc.mon.mon005.name"] = "Mỹ Nhân Bão Tố",
            ["loc.mon.b01.name"] = "Lãnh Chúa Chiến Trường"
        });
    }
}
