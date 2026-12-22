import { afterEach, describe, expect, it } from "vitest";
import {
  computeMarketBurnFee,
  formatFlameCrystals,
  getCurrencyBalance,
  getCurrencyDisplayName,
  hydrateCurrencyCatalog,
  isCraftingCurrency,
  resetCurrencyCatalogToDefaults,
} from "../game/currencyDisplay";

describe("currencyDisplay", () => {
  afterEach(() => resetCurrencyCatalogToDefaults());

  it("resolves canonical and legacy aliases and sums balances", () => {
    expect(getCurrencyDisplayName("Chaos")).toBe("Sundering Ember");
    expect(getCurrencyDisplayName("CUR_SUNDERING_EMBER")).toBe("Sundering Ember");
    expect(isCraftingCurrency("CUR_SUNDERING_EMBER")).toBe(true);
    expect(isCraftingCurrency("CUR_FLAME_DUST")).toBe(false);
    expect(getCurrencyBalance({ CUR_SUNDERING_EMBER: 2, Chaos: 3 }, "Chaos")).toBe(5);
  });

  it("formats Flame Crystals and computes market burn fee", () => {
    expect(formatFlameCrystals(250)).toBe("2.50 FC");
    expect(formatFlameCrystals(20_000)).toBe("2 Core");
    expect(computeMarketBurnFee(2, 3)).toBe(1);
    expect(computeMarketBurnFee(1, 3)).toBe(0);
  });

  it("hydrates metadata and burn fee from server catalog", () => {
    hydrateCurrencyCatalog([
      {
        id: "CUR_TEST_EMBER",
        displayName: "Test Ember",
        iconId: "Chaos",
        legacyOrb: "TestOrb",
        isCraftingOrb: true,
        burnFeePercent: 5,
        subunitValue: 50,
      },
    ]);
    expect(getCurrencyDisplayName("TestOrb")).toBe("Test Ember");
    expect(isCraftingCurrency("CUR_TEST_EMBER")).toBe(true);
    expect(computeMarketBurnFee(100)).toBe(5);
  });
});
