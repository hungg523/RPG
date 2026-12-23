import type { DerivedStatsDto, InventoryAndBuildSnapshot, PlayerTickDto } from "../api/types";

export const PLAYER_RESISTANCE_CAP = 50;
export const DEX_CRIT_BONUS_CAP = 30;
export const ARMOUR_BASE_CONST = 100;
export const ARMOUR_PER_LEVEL_CONST = 15;
export const MAX_ARMOUR_DR = 75;
export const BASE_ACCURACY = 100;
export const ACCURACY_PER_LEVEL = 5;
export const REF_ENEMY_EVA_PER_LEVEL = 8;
export const CANONICAL_DAMAGE_ORDER = ["Physical", "Fire", "Cold", "Lightning", "Acid", "Chaos"] as const;

export type DamageToneClass = "dmg-physical" | "dmg-fire" | "dmg-cold" | "dmg-lightning" | "dmg-acid" | "dmg-chaos";

export interface AttributeContributions {
  str: { bonusHp: number; bonusPhysPct: number };
  dex: { bonusAcc: number; bonusEva: number; bonusCritPct: number };
  int: { bonusMana: number; bonusEs: number; bonusElemPct: number };
}

export interface PendingAttributes {
  str: number;
  dex: number;
  int: number;
}

export interface AttributeMilestone {
  current: number;
  next: number;
  remaining: number;
  progressRatio: number;
}

export interface AttributeAllocationPreview {
  totalPending: number;
  hpDelta: number;
  manaDelta: number;
  esDelta: number;
  ehpDelta: number;
  accDelta: number;
  evaDelta: number;
  critDelta: number;
  physPctDelta: number;
  elemPctDelta: number;
  evadePctDelta: number;
  hitPctDelta: number;
  projectedHp: number;
  projectedMana: number;
  projectedEs: number;
  projectedEhp: number;
  projectedAcc: number;
  projectedEva: number;
  projectedCrit: number;
  projectedEvadePct: number;
  projectedHitPct: number;
}

export function computeAttributeContributions(d: DerivedStatsDto): AttributeContributions {
  return {
    str: { bonusHp: d.strength * 2, bonusPhysPct: Math.floor(d.strength / 10) * 0.5 },
    dex: {
      bonusAcc: d.dexterity,
      bonusEva: d.dexterity,
      bonusCritPct: Math.min(DEX_CRIT_BONUS_CAP, Math.round(Math.floor(d.dexterity / 10) * 0.2 * 10) / 10),
    },
    int: {
      bonusMana: d.intelligence * 2,
      bonusEs: Math.floor(d.intelligence / 2),
      bonusElemPct: Math.floor(d.intelligence / 10) * 0.5,
    },
  };
}

export function computeAttributeShares(d: DerivedStatsDto): { strPct: number; dexPct: number; intPct: number } {
  const total = d.strength + d.dexterity + d.intelligence;
  if (total <= 0) return { strPct: 33, dexPct: 33, intPct: 34 };
  const strPct = Math.round((d.strength / total) * 100);
  const dexPct = Math.round((d.dexterity / total) * 100);
  return { strPct, dexPct, intPct: 100 - strPct - dexPct };
}

export function computeArmourPhysicalReduction(armour: number, level: number): number {
  if (armour <= 0) return 0;
  const lvl = Math.max(1, level);
  const raw = (armour / (armour + ARMOUR_BASE_CONST + ARMOUR_PER_LEVEL_CONST * lvl)) * 100;
  return Math.round(Math.max(0, Math.min(MAX_ARMOUR_DR, raw)) * 10) / 10;
}

export function computeHitChancePct(accuracy: number, evasion: number): number {
  const denom = Math.max(1, accuracy + Math.max(0, evasion));
  return Math.round(Math.max(5, Math.min(100, (accuracy / denom) * 100)) * 10) / 10;
}

export function computeEvadeChancePct(evasion: number, attackerAccuracy: number): number {
  if (evasion <= 0) return 0;
  return Math.round(Math.max(0, Math.min(95, 100 - computeHitChancePct(attackerAccuracy, evasion))) * 10) / 10;
}

export function computeNextAttributeMilestone(value: number): AttributeMilestone {
  const safeVal = Math.max(0, Math.floor(value));
  const current = safeVal;
  const rem = safeVal % 10;
  const remaining = 10 - rem;
  const next = safeVal + remaining;
  return {
    current,
    next,
    remaining,
    progressRatio: rem / 10,
  };
}

export function computePerElementEhp(effectiveHp: number, clampedRes: number, armourDrPct = 0): number {
  const resEhp = (effectiveHp * (100 + clampedRes)) / 100;
  if (armourDrPct <= 0) return Math.round(resEhp);
  const clampedDr = Math.max(0, Math.min(MAX_ARMOUR_DR, armourDrPct)) / 100;
  return Math.round(resEhp / Math.max(0.25, 1 - clampedDr));
}

export function previewAttributeAllocation(
  d: DerivedStatsDto,
  level: number,
  pending: PendingAttributes
): AttributeAllocationPreview {
  const strAdd = Math.max(0, Math.floor(pending.str));
  const dexAdd = Math.max(0, Math.floor(pending.dex));
  const intAdd = Math.max(0, Math.floor(pending.int));
  const totalPending = strAdd + dexAdd + intAdd;

  const baseContrib = computeAttributeContributions(d);
  const nextStats: DerivedStatsDto = {
    ...d,
    strength: d.strength + strAdd,
    dexterity: d.dexterity + dexAdd,
    intelligence: d.intelligence + intAdd,
  };
  const nextContrib = computeAttributeContributions(nextStats);

  const hpDelta = nextContrib.str.bonusHp - baseContrib.str.bonusHp;
  const manaDelta = nextContrib.int.bonusMana - baseContrib.int.bonusMana;
  const esDelta = nextContrib.int.bonusEs - baseContrib.int.bonusEs;
  const ehpDelta = hpDelta + esDelta;
  const accDelta = nextContrib.dex.bonusAcc - baseContrib.dex.bonusAcc;
  const evaDelta = nextContrib.dex.bonusEva - baseContrib.dex.bonusEva;
  const critDelta = Math.round((nextContrib.dex.bonusCritPct - baseContrib.dex.bonusCritPct) * 10) / 10;
  const physPctDelta = Math.round((nextContrib.str.bonusPhysPct - baseContrib.str.bonusPhysPct) * 10) / 10;
  const elemPctDelta = Math.round((nextContrib.int.bonusElemPct - baseContrib.int.bonusElemPct) * 10) / 10;

  const refEnemyAcc = BASE_ACCURACY + Math.max(0, level - 1) * ACCURACY_PER_LEVEL;
  const refEnemyEva = Math.max(0, level - 1) * REF_ENEMY_EVA_PER_LEVEL;
  const curHit = d.estimatedHitChance ?? computeHitChancePct(d.accuracy, refEnemyEva);
  const curEva = d.estimatedEvadeChance ?? computeEvadeChancePct(d.evasion, refEnemyAcc);

  const projectedAcc = d.accuracy + accDelta;
  const projectedEva = d.evasion + evaDelta;
  const projectedHitPct = computeHitChancePct(projectedAcc, refEnemyEva);
  const projectedEvadePct = computeEvadeChancePct(projectedEva, refEnemyAcc);

  const projectedHp = Math.round(d.maxHealth + hpDelta);
  const projectedMana = Math.round(d.maxMana + manaDelta);
  const projectedEs = Math.round(d.maxEnergyShield + esDelta);
  const projectedEhp = Math.round(d.maxHealth + d.maxEnergyShield + ehpDelta);
  const projectedCrit = Math.round(Math.min(100, d.critChance + critDelta) * 10) / 10;

  return {
    totalPending,
    hpDelta,
    manaDelta,
    esDelta,
    ehpDelta,
    accDelta,
    evaDelta,
    critDelta,
    physPctDelta,
    elemPctDelta,
    evadePctDelta: Math.round((projectedEvadePct - curEva) * 10) / 10,
    hitPctDelta: Math.round((projectedHitPct - curHit) * 10) / 10,
    projectedHp,
    projectedMana,
    projectedEs,
    projectedEhp,
    projectedAcc,
    projectedEva,
    projectedCrit,
    projectedEvadePct,
    projectedHitPct,
  };
}

export function computeStatDeltas(
  prev: DerivedStatsDto | null,
  next: DerivedStatsDto
): Record<string, number> {
  if (!prev) return {};
  const deltas: Record<string, number> = {};
  const record = (key: string, a: number, b: number, precision = 1) => {
    const scale = 10 ** precision;
    const diff = Math.round((b - a) * scale) / scale;
    if (Math.abs(diff) >= 1 / scale) {
      deltas[key] = diff;
    }
  };

  record("strength", prev.strength, next.strength, 0);
  record("dexterity", prev.dexterity, next.dexterity, 0);
  record("intelligence", prev.intelligence, next.intelligence, 0);
  record("maxHealth", prev.maxHealth, next.maxHealth, 0);
  record("maxMana", prev.maxMana, next.maxMana, 0);
  record("maxEnergyShield", prev.maxEnergyShield, next.maxEnergyShield, 0);
  record("effectiveHp", prev.maxHealth + prev.maxEnergyShield, next.maxHealth + next.maxEnergyShield, 0);
  record("accuracy", prev.accuracy, next.accuracy, 0);
  record("evasion", prev.evasion, next.evasion, 0);
  record("armour", prev.armour, next.armour, 0);
  record("critChance", prev.critChance, next.critChance, 1);
  record("critMultiplier", prev.critMultiplier * 100, next.critMultiplier * 100, 0);
  record("blockChance", prev.blockChance, next.blockChance, 1);
  record("blockEffectiveness", prev.blockEffectiveness ?? 0, next.blockEffectiveness ?? 0, 1);
  record("attackSpeedMultiplier", prev.attackSpeedMultiplier ?? 1, next.attackSpeedMultiplier ?? 1, 2);
  record("spellSpeedMultiplier", prev.spellSpeedMultiplier ?? 1, next.spellSpeedMultiplier ?? 1, 2);
  record("cooldownReductionPercent", prev.cooldownReductionPercent ?? 0, next.cooldownReductionPercent ?? 0, 1);

  for (const key of Object.keys({ ...prev.resistances, ...next.resistances })) {
    record(`res.${key}`, prev.resistances[key] ?? 0, next.resistances[key] ?? 0, 0);
  }
  return deltas;
}

export interface ResistanceEntry {
  key: string;
  value: number;
  rawValue: number;
  overcap: number;
  damageTakenPct: number;
  elementEhp: number;
  penetration: number;
  fillRatio: number;
  isNegative: boolean;
  isCapped: boolean;
}

export interface CombatSummary {
  effectiveHp: number;
  physicalDrPct: number;
  primarySkill: { skillName: string; estimatedDps: number } | null;
  orderedResistances: ResistanceEntry[];
  cappedResistCount: number;
  negativeResistCount: number;
  avgResistance: number;
  questCounts: { total: number; active: number; ready: number; completed: number };
}

export function computeCombatSummary(build: InventoryAndBuildSnapshot): CombatSummary {
  const d = build.derivedStats;
  const effectiveHp = Math.round(d.maxHealth + d.maxEnergyShield);
  const physicalDrPct =
    typeof d.estimatedPhysicalReduction === "number"
      ? d.estimatedPhysicalReduction
      : computeArmourPhysicalReduction(d.armour, build.level);
  const canonicalIndexes = new Map<string, number>(CANONICAL_DAMAGE_ORDER.map((key, index) => [key, index]));
  const orderedResistances = Object.entries(d.resistances)
    .sort(([a], [b]) => {
      const ai = canonicalIndexes.get(a);
      const bi = canonicalIndexes.get(b);
      if (ai !== undefined || bi !== undefined) return (ai ?? Number.MAX_SAFE_INTEGER) - (bi ?? Number.MAX_SAFE_INTEGER);
      return a.localeCompare(b);
    })
    .map(([key, value]) => {
      const rawValue = d.rawResistances?.[key] ?? value;
      const overcap = rawValue > PLAYER_RESISTANCE_CAP ? Math.round(rawValue - PLAYER_RESISTANCE_CAP) : 0;
      const damageTakenPct = Math.round((100 / (100 + value)) * 1000) / 10;
      const elementEhp = computePerElementEhp(effectiveHp, value, key === "Physical" ? physicalDrPct : 0);
      const penetration = d.penetrations?.[key] ?? 0;
      return {
        key,
        value,
        rawValue,
        overcap,
        damageTakenPct,
        elementEhp,
        penetration,
        fillRatio: Math.max(0, Math.min(1, Math.abs(value) / PLAYER_RESISTANCE_CAP)),
        isNegative: value < 0,
        isCapped: value >= PLAYER_RESISTANCE_CAP,
      };
    });
  const skills = [...build.skillBar].sort((a, b) => b.estimatedDps - a.estimatedDps);
  const quests = build.quests ?? [];
  const ready = quests.filter((quest) => quest.status === "ReadyToTurnIn").length;
  return {
    effectiveHp,
    physicalDrPct,
    primarySkill: skills.length ? { skillName: skills[0].skillName, estimatedDps: skills[0].estimatedDps } : null,
    orderedResistances,
    cappedResistCount: orderedResistances.filter((entry) => entry.isCapped).length,
    negativeResistCount: orderedResistances.filter((entry) => entry.isNegative).length,
    avgResistance: orderedResistances.length
      ? Math.round(orderedResistances.reduce((sum, entry) => sum + entry.value, 0) / orderedResistances.length)
      : 0,
    questCounts: {
      total: quests.length,
      active: quests.filter((quest) => quest.status === "Active" || quest.status === "InProgress" || quest.status === "ReadyToTurnIn").length,
      ready,
      completed: quests.filter((quest) => quest.status === "Completed").length,
    },
  };
}

export interface XpProgress { current: number; required: number; ratio: number; percent: number }
export function computeXpProgress(livePlayer?: PlayerTickDto | null): XpProgress | null {
  if (!livePlayer || livePlayer.nextLevelXp <= livePlayer.currentLevelFloorXp) return null;
  const required = livePlayer.nextLevelXp - livePlayer.currentLevelFloorXp;
  const current = Math.max(0, livePlayer.experienceTotal - livePlayer.currentLevelFloorXp);
  const ratio = Math.max(0, Math.min(1, current / required));
  return { current, required, ratio, percent: Math.round(ratio * 100) };
}

export function getDamageToneClass(damageType: string): DamageToneClass {
  switch (damageType.toLowerCase()) {
    case "fire": return "dmg-fire";
    case "cold": return "dmg-cold";
    case "lightning": return "dmg-lightning";
    case "acid": return "dmg-acid";
    case "chaos": return "dmg-chaos";
    default: return "dmg-physical";
  }
}
