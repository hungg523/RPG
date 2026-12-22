import type { GroundLootDto } from "../api/types";
import type { AutoPickupFilter, LootFilterMode } from "./gameSettings";
import { getCanvasTheme } from "./render/themeTokens";

export type LootCategory =
  | "FlameCrystal"
  | "Currency"
  | "Component"
  | "AshmarkedRelic"
  | "Unique"
  | "Equipment";

export interface LootFilterEvaluation {
  visible: boolean;
  highlight: boolean;
  beamColor: string | null;
  autoPickup: boolean;
  category: LootCategory;
}

const RARITY_RANK: Record<string, number> = {
  Common: 0,
  Magic: 1,
  Rare: 2,
  Unique: 3,
};

const VALID_CATEGORIES = new Set<LootCategory>([
  "FlameCrystal",
  "Currency",
  "Component",
  "AshmarkedRelic",
  "Unique",
  "Equipment",
]);

export function classifyGroundLoot(loot: GroundLootDto): LootCategory {
  if (loot.category && VALID_CATEGORIES.has(loot.category as LootCategory)) {
    return loot.category as LootCategory;
  }
  if (loot.monsterInfrequentId) return "AshmarkedRelic";
  const id = `${loot.baseItemId ?? ""} ${loot.displayName ?? ""}`.toUpperCase();
  if (
    id.includes("FLAME CRYSTAL") ||
    id.includes("FLAME_CRYSTAL") ||
    id.includes("SOVEREIGN FLAME CORE") ||
    id.includes("FLAME SAND") ||
    id.includes("FLAME DUST")
  ) {
    return "FlameCrystal";
  }
  if (
    id.includes("CUR_") ||
    id.includes("ORB_") ||
    id.includes("KINDLING MARK") ||
    id.includes("SUNDERING EMBER") ||
    id.includes("ASHEN SEAL") ||
    id.includes("SOVEREIGN BRAND") ||
    id.includes("FURNACE BLOOM") ||
    id.includes("CINDERWAKE SPARK")
  ) {
    return "Currency";
  }
  if (id.includes("CMP")) return "Component";
  if (loot.displayName.startsWith("[MI]") || id.includes("ASHMARKED")) return "AshmarkedRelic";
  if (loot.rarity === "Unique" || loot.uniqueId) return "Unique";
  return "Equipment";
}

export function evaluateGroundLoot(
  loot: GroundLootDto,
  mode: LootFilterMode,
  autoPickupMode: AutoPickupFilter,
  altHeld: boolean
): LootFilterEvaluation {
  const theme = getCanvasTheme();
  const category = classifyGroundLoot(loot);
  const rank = RARITY_RANK[loot.rarity] ?? 0;

  let visible = true;
  let highlight = false;
  let beamColor: string | null =
    loot.rarity === "Unique"
      ? theme.rarityUnique
      : loot.rarity === "Rare"
        ? theme.rarityRare
        : null;

  if (category === "FlameCrystal") {
    visible = true;
    highlight = true;
    beamColor = theme.flameCrystal;
  } else if (
    category === "Currency" ||
    category === "Component" ||
    category === "AshmarkedRelic" ||
    category === "Unique"
  ) {
    visible = true;
    highlight = category !== "Currency";
    beamColor =
      category === "Unique"
        ? theme.rarityUnique
        : category === "AshmarkedRelic"
          ? theme.beneficialTeal
          : category === "Component"
            ? theme.rarityMagic
            : theme.textGold;
  } else {
    switch (mode) {
      case "unique":
        visible = rank >= 3;
        break;
      case "rare":
      case "strict":
        visible = rank >= 2;
        break;
      case "magic":
      case "standard":
        visible = rank >= 1;
        break;
      case "all":
      case "starter":
      default:
        visible = true;
        break;
    }
  }

  if (altHeld) visible = true;

  const autoPickup =
    autoPickupMode === "all"
      ? true
      : autoPickupMode === "currency"
        ? category === "FlameCrystal" || category === "Currency" || category === "Component"
        : autoPickupMode === "rare"
          ? rank >= 2 ||
            category === "FlameCrystal" ||
            category === "Currency" ||
            category === "Component" ||
            category === "AshmarkedRelic" ||
            category === "Unique"
          : false;

  return { visible, highlight, beamColor, autoPickup, category };
}
