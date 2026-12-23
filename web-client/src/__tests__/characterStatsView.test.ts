import { describe, expect, it } from "vitest";
import type { DerivedStatsDto, InventoryAndBuildSnapshot, PlayerTickDto } from "../api/types";
import {
  computeArmourPhysicalReduction,
  computeAttributeContributions,
  computeAttributeShares,
  computeCombatSummary,
  computeNextAttributeMilestone,
  computePerElementEhp,
  computeStatDeltas,
  computeXpProgress,
  getDamageToneClass,
  previewAttributeAllocation,
} from "../game/characterStatsView";

function stats(strength = 0, dexterity = 0, intelligence = 0, resistances: Record<string, number> = {}): DerivedStatsDto {
  return { strength, dexterity, intelligence, maxHealth: 100, maxMana: 50, maxEnergyShield: 25, accuracy: 0, evasion: 0, armour: 0, critChance: 0, critMultiplier: 0, blockChance: 0, resistances };
}

function build(overrides: Partial<InventoryAndBuildSnapshot> = {}): InventoryAndBuildSnapshot {
  return {
    characterId: "c1", characterName: "Test", archetype: "", level: 1, unspentAttributePoints: 0, unspentPassivePoints: 0,
    totalPassivePointsEarned: 0, equipment: {}, bagItems: [], overflowItems: [], currencyStash: {}, componentStash: {},
    skillBar: [], unlockedSkillIds: [], unlockedSupportIds: [], allocatedPassiveIds: [], fishboneNodeRanks: {}, derivedStats: stats(),
    unlockedWaypointIds: [], clearedAreaIds: [], completedActIds: [], currentAreaId: "", currentEndgameTier: 0,
    highestTierUnlocked: 0, lastStatusToast: "", ...overrides,
  };
}

describe("character stats view", () => {
  it("computes attribute scaling with canonical 30% DEX crit cap", () => {
    expect(computeAttributeContributions(stats(10, 10, 10))).toEqual({
      str: { bonusHp: 20, bonusPhysPct: 0.5 }, dex: { bonusAcc: 10, bonusEva: 10, bonusCritPct: 0.2 },
      int: { bonusMana: 20, bonusEs: 5, bonusElemPct: 0.5 },
    });
    expect(computeAttributeContributions(stats(25, 30, 25)).str).toEqual({ bonusHp: 50, bonusPhysPct: 1 });
    expect(computeAttributeContributions(stats(25, 30, 25)).dex.bonusCritPct).toBe(0.6);
    expect(computeAttributeContributions(stats(25, 30, 25)).int).toEqual({ bonusMana: 50, bonusEs: 12, bonusElemPct: 1 });
    expect(computeAttributeContributions(stats(0, 2000, 0)).dex.bonusCritPct).toBe(30);
  });

  it("normalizes attribute shares and handles zero totals", () => {
    expect(computeAttributeShares(stats(10, 20, 30))).toEqual({ strPct: 17, dexPct: 33, intPct: 50 });
    expect(computeAttributeShares(stats())).toEqual({ strPct: 33, dexPct: 33, intPct: 34 });
  });

  it("orders resistances and summarizes caps, overcaps, vulnerabilities, and average", () => {
    const summary = computeCombatSummary(build({
      derivedStats: {
        ...stats(0, 0, 0, { Fire: 50, Physical: 25, Cold: -10, Arcane: 75, Acid: 49, Chaos: 100, Lightning: 0 }),
        rawResistances: { Fire: 64, Physical: 25, Cold: -10, Arcane: 75, Acid: 49, Chaos: 100, Lightning: 0 },
      },
    }));
    expect(summary.orderedResistances.map((entry) => entry.key)).toEqual(["Physical", "Fire", "Cold", "Lightning", "Acid", "Chaos", "Arcane"]);
    expect(summary.cappedResistCount).toBe(3);
    expect(summary.negativeResistCount).toBe(1);
    expect(summary.orderedResistances.find((entry) => entry.key === "Fire")).toMatchObject({ rawValue: 64, overcap: 14, isCapped: true });
    expect(summary.orderedResistances.find((entry) => entry.key === "Cold")).toMatchObject({ isNegative: true, fillRatio: 0.2 });
    expect(summary.avgResistance).toBe(41);
  });

  it("computes armour reduction, attribute milestones, allocation preview, element EHP, and stat deltas", () => {
    expect(computeArmourPhysicalReduction(250, 10)).toBe(50);
    expect(computeArmourPhysicalReduction(100000, 1)).toBe(75);
    expect(computeArmourPhysicalReduction(0, 10)).toBe(0);

    expect(computeNextAttributeMilestone(13)).toEqual({ current: 13, next: 20, remaining: 7, progressRatio: 0.3 });
    expect(computeNextAttributeMilestone(20)).toEqual({ current: 20, next: 30, remaining: 10, progressRatio: 0 });

    const base = { ...stats(10, 18, 10), accuracy: 120, evasion: 30, critChance: 5.2 };
    const prev = previewAttributeAllocation(base, 5, { str: 2, dex: 2, int: 2 });
    expect(prev.totalPending).toBe(6);
    expect(prev.hpDelta).toBe(4);
    expect(prev.manaDelta).toBe(4);
    expect(prev.esDelta).toBe(1);
    expect(prev.ehpDelta).toBe(5);
    expect(prev.critDelta).toBe(0.2);

    expect(computePerElementEhp(100, 50, 0)).toBe(150);
    expect(computePerElementEhp(100, 0, 50)).toBe(200);

    const next = { ...base, strength: 15, maxHealth: 110, resistances: { Fire: 12 } };
    expect(computeStatDeltas(base, next)).toMatchObject({ strength: 5, maxHealth: 10, effectiveHp: 10, "res.Fire": 12 });
    expect(computeStatDeltas(null, next)).toEqual({});
  });

  it("summarizes effective health, primary skill, and quest statuses", () => {
    const summary = computeCombatSummary(build({
      skillBar: [
        { skillName: "First", estimatedDps: 20 } as InventoryAndBuildSnapshot["skillBar"][number],
        { skillName: "Best", estimatedDps: 40 } as InventoryAndBuildSnapshot["skillBar"][number],
      ],
      quests: ["Active", "InProgress", "ReadyToTurnIn", "Completed", "Locked"].map((status) => ({ status }) as InventoryAndBuildSnapshot["quests"] extends (infer Q)[] | undefined ? Q : never),
    }));
    expect(summary.effectiveHp).toBe(125);
    expect(summary.primarySkill).toEqual({ skillName: "Best", estimatedDps: 40 });
    expect(summary.questCounts).toEqual({ total: 5, active: 3, ready: 1, completed: 1 });
    expect(computeCombatSummary(build()).primarySkill).toBeNull();
  });

  it("clamps XP progress and returns null for invalid ranges", () => {
    const player = { nextLevelXp: 200, currentLevelFloorXp: 100, experienceTotal: 150 } as PlayerTickDto;
    expect(computeXpProgress(player)).toEqual({ current: 50, required: 100, ratio: 0.5, percent: 50 });
    expect(computeXpProgress({ ...player, experienceTotal: 300 })).toMatchObject({ ratio: 1, percent: 100 });
    expect(computeXpProgress({ ...player, experienceTotal: 20 })).toMatchObject({ current: 0, ratio: 0, percent: 0 });
    expect(computeXpProgress(null)).toBeNull();
    expect(computeXpProgress({ ...player, nextLevelXp: 100 })).toBeNull();
  });

  it("maps damage types to tone classes with a physical fallback", () => {
    expect(getDamageToneClass("Physical")).toBe("dmg-physical");
    expect(getDamageToneClass("FIRE")).toBe("dmg-fire");
    expect(getDamageToneClass("Cold")).toBe("dmg-cold");
    expect(getDamageToneClass("Lightning")).toBe("dmg-lightning");
    expect(getDamageToneClass("Acid")).toBe("dmg-acid");
    expect(getDamageToneClass("Chaos")).toBe("dmg-chaos");
    expect(getDamageToneClass("unknown")).toBe("dmg-physical");
  });
});
