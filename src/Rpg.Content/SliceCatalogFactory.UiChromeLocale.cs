using Rpg.Core.Common;

namespace Rpg.Content;

public static partial class SliceCatalogFactory
{
    private static void RegisterUiChromeStrings()
    {
        (string Key, string En, string Vi)[] pairs =
        [
            ("loc.ui.main.new_expedition", "NEW EXPEDITION & STARTER CLASS", "KHỞI HÀNH MỚI & HƯỚNG NHÂN VẬT"),
            ("loc.ui.main.archives", "ASHWALKER ARCHIVES (3 MANUAL + AUTOSAVE)", "HỒ SƠ LƯU TRỮ (3 Ô + TỰ ĐỘNG)"),
            ("loc.ui.main.start_lv1", "Start Lv.1 Intro (AR01 -> Hub -> Act I)", "Bắt đầu Lv.1 Intro (AR01 -> Trại -> Màn I)"),
            ("loc.ui.main.start_sandbox", "Start Lv.24 Sandbox Preview", "Vào nhanh Lv.24 Thử nghiệm"),
            ("loc.ui.hud.vitals", "VITALS", "SINH LỰC"),
            ("loc.ui.hud.quest_header", "EXPEDITION OBJECTIVES", "MỤC TIÊU HÀNH TRÌNH"),
            ("loc.ui.inv.paperdoll", "PAPER-DOLL EQUIPMENT (10 SLOTS) — SET I / II", "TRANG BỊ NHÂN VẬT (10 Ô) — BỘ I / II"),
            ("loc.ui.inv.satchel", "CARAVAN SATCHEL & STASH GRID (12 × 8)", "TÚI ĐỒ LỮ HÀNH & RƯƠNG (12 × 8)"),
            ("loc.ui.skills.mastery", "MASTERY THERMOMETER", "THANH THÔNG THẠO KỸ NĂNG"),
            ("loc.ui.skills.roster", "ACTIVE SKILLS ROSTER (SKL001–SKL010)", "DANH SÁCH KỸ NĂNG CHỦ ĐỘNG (SKL001–SKL010)"),
            ("loc.ui.skills.supports", "SUPPORT GEMS (SUP001–SUP012 COMPATIBILITY MATRIX)", "NGỌC HỖ TRỢ (MA TRẬN TƯƠNG THÍCH SUP001–SUP012)"),
            ("loc.ui.skills.fishbone", "DEEP FISHBONE SPECIALIZATION (10 NODES / CORE SKILL)", "NHÁNH XƯƠNG CÁ CHUYÊN SÂU (10 NÚT / KỸ NĂNG LÕI)"),
            ("loc.ui.skills.gem_sockets", "EQUIPPED ITEM GEM SOCKETS (CMP001–CMP008)", "NGỌC KHẢM TRANG BỊ ĐANG MẶC (CMP001–CMP008)"),
            ("loc.ui.map.route_header", "RIFTGATE & MONOLITH EXPEDITION ROUTE", "TUYẾN CỔNG KHE NỨT & ĐÀI CỘNG HƯỞNG"),
            ("loc.ui.map.tier_header", "MAP DEVICE & CORRUPTION TIERS", "THIẾT BỊ BẢN ĐỒ & BẬC THA HÓA"),
            ("loc.ui.map.affix_header", "INSCRIBED MAP AFFIXES", "DÒNG BIẾN ĐỔI BẢN ĐỒ"),
            ("loc.ui.map.lore_header", "INQUISITOR'S CHRONICLE", "BIÊN NIÊN SỬ THANH TRA")
        ];

        foreach (var (key, en, _) in pairs)
        {
            Loc.Register(key, en);
        }

        Loc.RegisterLocaleRange("vi", pairs.Select(p => new KeyValuePair<string, string>(p.Key, p.Vi)));
    }
}
