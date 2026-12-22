export interface CanonicalCurrencyMeta {
  canonicalId: string;
  legacyOrb: string;
  displayName: string;
  iconId: string;
  subunitValue: number;
}

export const FLAME_CRYSTAL_SUBUNIT = 100;
export const SOVEREIGN_CORE_SUBUNIT = 10_000;
export const MARKET_BURN_FEE_PERCENT = 3;

export const CANONICAL_CRAFTING_CURRENCIES: readonly CanonicalCurrencyMeta[] = [
  { canonicalId: "CUR_KINDLING_MARK", legacyOrb: "Transmutation", displayName: "Kindling Mark", iconId: "Transmutation", subunitValue: 1 },
  { canonicalId: "CUR_CINDERWAKE_SPARK", legacyOrb: "Alteration", displayName: "Cinderwake Spark", iconId: "Alteration", subunitValue: 2 },
  { canonicalId: "CUR_ASHEN_SEAL", legacyOrb: "Regal", displayName: "Ashen Seal", iconId: "Regal", subunitValue: 10 },
  { canonicalId: "CUR_FURNACE_BLOOM", legacyOrb: "Alchemy", displayName: "Furnace Bloom", iconId: "Alchemy", subunitValue: 10 },
  { canonicalId: "CUR_SUNDERING_EMBER", legacyOrb: "Chaos", displayName: "Sundering Ember", iconId: "Chaos", subunitValue: 25 },
  { canonicalId: "CUR_SOVEREIGN_BRAND", legacyOrb: "Exalted", displayName: "Sovereign Brand", iconId: "Exalted", subunitValue: 100 },
];

const EXTRA_CURRENCIES: Record<string, CanonicalCurrencyMeta> = {
  CUR_FLAME_DUST: { canonicalId: "CUR_FLAME_DUST", legacyOrb: "FlameDust", displayName: "Flame Dust", iconId: "FlameDust", subunitValue: 1 },
  CUR_FLAME_SAND: { canonicalId: "CUR_FLAME_SAND", legacyOrb: "FlameSand", displayName: "Flame Sand", iconId: "FlameSand", subunitValue: 10 },
  CUR_FLAME_CRYSTAL: { canonicalId: "CUR_FLAME_CRYSTAL", legacyOrb: "FlameCrystal", displayName: "Flame Crystal", iconId: "FlameCrystal", subunitValue: 100 },
  CUR_SOVEREIGN_CORE: { canonicalId: "CUR_SOVEREIGN_CORE", legacyOrb: "SovereignFlameCore", displayName: "Sovereign Flame Core", iconId: "SovereignFlameCore", subunitValue: 10_000 },
};

const LOOKUP = new Map<string, CanonicalCurrencyMeta>();
for (const entry of [...CANONICAL_CRAFTING_CURRENCIES, ...Object.values(EXTRA_CURRENCIES)]) {
  LOOKUP.set(entry.canonicalId.toLowerCase(), entry);
  LOOKUP.set(entry.legacyOrb.toLowerCase(), entry);
  LOOKUP.set(entry.displayName.toLowerCase(), entry);
}

export function resolveCurrencyMeta(rawKey: string | null | undefined): CanonicalCurrencyMeta | null {
  if (!rawKey) return null;
  return LOOKUP.get(rawKey.trim().toLowerCase()) ?? null;
}

export function getCurrencyDisplayName(rawKey: string | null | undefined): string {
  return resolveCurrencyMeta(rawKey)?.displayName ?? rawKey ?? "";
}

export function getCurrencyIconId(rawKey: string | null | undefined): string {
  return resolveCurrencyMeta(rawKey)?.iconId ?? rawKey ?? "FlameCrystal";
}

export function getCurrencyBalance(stash: Record<string, number>, rawKey: string): number {
  const meta = resolveCurrencyMeta(rawKey);
  if (!meta) return stash[rawKey] ?? 0;
  return (stash[meta.canonicalId] ?? 0) + (stash[meta.legacyOrb] ?? 0);
}

export function formatFlameCrystals(dustSubunits: number): string {
  const abs = Math.abs(Math.trunc(dustSubunits));
  const sign = dustSubunits < 0 ? "-" : "";
  if (abs >= SOVEREIGN_CORE_SUBUNIT && abs % SOVEREIGN_CORE_SUBUNIT === 0) {
    return `${sign}${abs / SOVEREIGN_CORE_SUBUNIT} Core`;
  }
  const whole = Math.floor(abs / FLAME_CRYSTAL_SUBUNIT);
  const frac = String(abs % FLAME_CRYSTAL_SUBUNIT).padStart(2, "0");
  return `${sign}${whole}.${frac} FC`;
}

export function formatCurrencyAsFc(rawKey: string, units: number): string {
  const meta = resolveCurrencyMeta(rawKey);
  if (!meta || units <= 0) return "";
  return formatFlameCrystals(meta.subunitValue * units);
}

export function computeMarketBurnFee(amount: number, feePercent = MARKET_BURN_FEE_PERCENT): number {
  if (amount <= 0 || feePercent <= 0) return 0;
  const burn = Math.floor((amount * feePercent + 99) / 100);
  return burn >= amount ? 0 : burn;
}
