import { describe, expect, it } from "vitest";
import { classifyGroundLoot, evaluateGroundLoot } from "../game/lootFilter";
import type { GroundLootDto } from "../api/types";

function makeLoot(overrides: Partial<GroundLootDto>): GroundLootDto {
  return {
    itemInstanceId: "item-1",
    displayName: "Iron Sword",
    baseItemId: "BASE001",
    uniqueId: null,
    rarity: "Common",
    position: { x: 0, y: 0 },
    ...overrides,
  };
}

describe("lootFilter", () => {
  it("prefers server-supplied category and monsterInfrequentId over heuristics", () => {
    expect(classifyGroundLoot(makeLoot({ category: "Component", displayName: "Plain Name" }))).toBe("Component");
    expect(classifyGroundLoot(makeLoot({ monsterInfrequentId: "MI001", displayName: "Cleaver" }))).toBe("AshmarkedRelic");
    expect(classifyGroundLoot(makeLoot({ displayName: "100 Flame Crystal" }))).toBe("FlameCrystal");
  });

  it("filters equipment by mode while keeping high-priority drops visible and auto-pickup aligned", () => {
    const common = makeLoot({ rarity: "Common" });
    expect(evaluateGroundLoot(common, "strict", "currency", false).visible).toBe(false);
    expect(evaluateGroundLoot(common, "strict", "currency", true).visible).toBe(true);

    const flame = makeLoot({ category: "FlameCrystal", rarity: "Common" });
    const evalFlame = evaluateGroundLoot(flame, "unique", "currency", false);
    expect(evalFlame.visible).toBe(true);
    expect(evalFlame.highlight).toBe(true);
    expect(evalFlame.autoPickup).toBe(true);
  });
});
