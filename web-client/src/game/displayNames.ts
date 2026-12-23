import type { CatalogResponse } from "../api/types";
import type { UiLang } from "../i18n/uiText";

const ARCHETYPE_NAMES: Record<string, Record<UiLang, string>> = {
  ASHWALKER_MALE: { en: "Male Ashwalker", vi: "Tro Hành Giả (Nam)" },
  ASHWALKER_FEMALE: { en: "Female Ashwalker", vi: "Tro Hành Giả (Nữ)" },
  ASHWALKER: { en: "Ashwalker", vi: "Tro Hành Giả" },
  ARCANIST: { en: "Arcanist", vi: "Pháp Sư Tro" },
  VANGUARD: { en: "Vanguard", vi: "Tiên Phong" },
  ASSASSIN: { en: "Assassin", vi: "Sát Thủ" },
};

const SLOT_NAMES: Record<string, Record<UiLang, string>> = {
  MainHand: { en: "Main Hand", vi: "Vũ khí chính" },
  OffHand: { en: "Off Hand", vi: "Tay phụ" },
  Helm: { en: "Helm", vi: "Mũ" },
  Chest: { en: "Chest", vi: "Áo giáp" },
  Gloves: { en: "Gloves", vi: "Găng tay" },
  Boots: { en: "Boots", vi: "Ủng" },
  Amulet: { en: "Amulet", vi: "Dây chuyền" },
  RingLeft: { en: "Left Ring", vi: "Nhẫn trái" },
  RingRight: { en: "Right Ring", vi: "Nhẫn phải" },
  Quiver: { en: "Quiver", vi: "Ống tên" },
};

const RARITY_NAMES: Record<string, Record<UiLang, string>> = {
  Common: { en: "Common", vi: "Thường" },
  Magic: { en: "Magic", vi: "Phép thuật" },
  Rare: { en: "Rare", vi: "Hiếm" },
  Unique: { en: "Unique", vi: "Độc bản" },
};

const DAMAGE_TYPE_NAMES: Record<string, Record<UiLang, string>> = {
  Physical: { en: "Physical", vi: "Vật lý" },
  Fire: { en: "Fire", vi: "Lửa" },
  Cold: { en: "Cold", vi: "Băng" },
  Lightning: { en: "Lightning", vi: "Sét" },
  Chaos: { en: "Chaos", vi: "Hỗn mang" },
  Acid: { en: "Acid", vi: "Axit" },
};

const QUEST_STATUS_NAMES: Record<string, Record<UiLang, string>> = {
  Available: { en: "Available", vi: "Có thể nhận" },
  Active: { en: "In Progress", vi: "Đang thực hiện" },
  InProgress: { en: "In Progress", vi: "Đang thực hiện" },
  ReadyToTurnIn: { en: "Ready to Turn In", vi: "Sẵn sàng trả" },
  Completed: { en: "Completed", vi: "Hoàn thành" },
};

const AREA_FALLBACK_NAMES: Record<string, string> = {
  AR01: "Ashen Fields",
  AR02: "Sunken Crypt",
  AR03: "Warlord's Keep",
  AR04: "Hearthfall Sanctuary",
  AR05: "The Glass March",
  AR06: "Cinderwatch Bastion",
  AR07: "Drowned Ossuary",
  AR08: "Pass of Spears",
  AR09: "Ashglass Caldera",
  AR10: "Stillmere",
  AR11: "Roarcliff",
  AR12: "Weeping Fen",
  AR13: "Deepmouth",
  AR14: "The Sundered Mile",
  AR15: "Ironwatch Camp",
  AR16: "Frosthollow Haven",
};

const SCREEN_NAMES: Record<string, Record<UiLang, string>> = {
  Inventory: { en: "Satchel & Crafting", vi: "Túi đồ & Chế tạo" },
  Map: { en: "World Atlas", vi: "Bản đồ Thế giới" },
  Market: { en: "Player Market", vi: "Chợ Người chơi" },
  Stash: { en: "Shared Vault", vi: "Rương Chung" },
  Character: { en: "Character Sheet", vi: "Bảng Nhân vật" },
  Lore: { en: "Journal & Quests", vi: "Nhật ký & Nhiệm vụ" },
};

export function getArchetypeLabel(archetype: string, lang: UiLang): string {
  return ARCHETYPE_NAMES[(archetype ?? "").toUpperCase()]?.[lang] ?? archetype.replace(/_/g, " ");
}

export function getSlotLabel(slot: string, lang: UiLang): string {
  return SLOT_NAMES[slot]?.[lang] ?? slot;
}

export function getRarityLabel(rarity: string, lang: UiLang): string {
  return RARITY_NAMES[rarity]?.[lang] ?? rarity;
}

export function getDamageTypeLabel(damageType: string, lang: UiLang): string {
  return DAMAGE_TYPE_NAMES[damageType]?.[lang] ?? damageType;
}

export function getQuestStatusLabel(status: string, lang: UiLang): string {
  return QUEST_STATUS_NAMES[status]?.[lang] ?? status;
}

export function getScreenLabel(screen: string, lang: UiLang): string {
  return SCREEN_NAMES[screen]?.[lang] ?? screen;
}

export function getAreaDisplayName(areaId: string, catalog?: CatalogResponse | null): string {
  const fromCatalog = catalog?.maps.find((m) => m.id === areaId)?.name;
  if (fromCatalog) return fromCatalog;
  return AREA_FALLBACK_NAMES[areaId] ?? areaId;
}

export function getSkillDisplayName(skillId: string, catalog?: CatalogResponse | null): string {
  return catalog?.skills.find((s) => s.id === skillId)?.name ?? skillId;
}

export function getSupportDisplayName(supportId: string, catalog?: CatalogResponse | null): string {
  return catalog?.supports.find((s) => s.id === supportId)?.name ?? supportId;
}

export function getComponentDisplayName(componentId: string, catalog?: CatalogResponse | null): string {
  return catalog?.components.find((c) => c.id === componentId)?.name ?? componentId;
}

export function formatReadableId(rawId: string): string {
  return rawId
    .replace(/^(LORE|ACH|BOSS|NPC|CMP|SKL|SUP|CUR)_/i, "")
    .replace(/_/g, " ")
    .toLowerCase()
    .replace(/\b\w/g, (c) => c.toUpperCase());
}

export function isSupportCompatibleWithSkill(
  skill: { tags: string[] } | undefined,
  support: { requiredTags: string[]; excludedTags: string[] }
): { compatible: boolean; reason?: string } {
  if (!skill) return { compatible: false, reason: "Select a skill first" };
  const skillTags = new Set(skill.tags.map((t) => t.toLowerCase()));
  for (const excluded of support.excludedTags ?? []) {
    if (skillTags.has(excluded.toLowerCase())) {
      return { compatible: false, reason: `Incompatible tag: ${excluded}` };
    }
  }
  const req = support.requiredTags ?? [];
  if (req.length > 0 && !req.some((tag) => skillTags.has(tag.toLowerCase()))) {
    return { compatible: false, reason: `Requires: ${req.join(" / ")}` };
  }
  return { compatible: true };
}
