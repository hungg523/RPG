namespace Rpg.Core.Items;

/// <summary>
/// Canonical Torchlight-style Flame Crystal economy definitions backed by exact integer FlameDust subunits.
/// Preserves zero floating-point drift and maps legacy CurrencyOrbType names cleanly without breaking saves.
/// </summary>
public sealed record CanonicalCurrencyDef(
    string Id,
    string DisplayName,
    long SubunitValue,
    bool IsPrimaryTradeUnit,
    CurrencyOrbType? LegacyOrbType = null);

public static class FlameCrystalEconomy
{
    public const long DustSubunit = 1L;
    public const long SandSubunit = 10L;
    public const long CrystalSubunit = 100L;
    public const long SovereignCoreSubunit = 10_000L;

    public const string IdFlameDust = "CUR_FLAME_DUST";
    public const string IdFlameSand = "CUR_FLAME_SAND";
    public const string IdFlameCrystal = "CUR_FLAME_CRYSTAL";
    public const string IdSovereignCore = "CUR_SOVEREIGN_CORE";

    public const string IdKindlingMark = "CUR_KINDLING_MARK";
    public const string IdCinderwakeSpark = "CUR_CINDERWAKE_SPARK";
    public const string IdAshenSeal = "CUR_ASHEN_SEAL";
    public const string IdFurnaceBloom = "CUR_FURNACE_BLOOM";
    public const string IdSunderingEmber = "CUR_SUNDERING_EMBER";
    public const string IdSovereignBrand = "CUR_SOVEREIGN_BRAND";

    public const int DefaultMarketBurnFeePercent = 3;

    public static IReadOnlyList<CanonicalCurrencyDef> All { get; } =
    [
        new(IdFlameDust, "Flame Dust", DustSubunit, false),
        new(IdFlameSand, "Flame Sand", SandSubunit, false),
        new(IdFlameCrystal, "Flame Crystal", CrystalSubunit, true),
        new(IdSovereignCore, "Sovereign Flame Core", SovereignCoreSubunit, false),
        new(IdKindlingMark, "Kindling Mark", DustSubunit, false, CurrencyOrbType.Transmutation),
        new(IdCinderwakeSpark, "Cinderwake Spark", 2L, false, CurrencyOrbType.Alteration),
        new(IdAshenSeal, "Ashen Seal", SandSubunit, false, CurrencyOrbType.Regal),
        new(IdFurnaceBloom, "Furnace Bloom", SandSubunit, false, CurrencyOrbType.Alchemy),
        new(IdSunderingEmber, "Sundering Ember", 25L, false, CurrencyOrbType.Chaos),
        new(IdSovereignBrand, "Sovereign Brand", CrystalSubunit, false, CurrencyOrbType.Exalted)
    ];

    public static long ComputeMarketBurnFee(long grossDustSubunits, int feePercent = DefaultMarketBurnFeePercent)
    {
        if (grossDustSubunits <= 0 || feePercent <= 0) return 0L;
        return Math.Max(0L, (grossDustSubunits * feePercent + 99) / 100);
    }

    public static long ComputeMarketNetPayout(long grossAmount, int feePercent = DefaultMarketBurnFeePercent)
    {
        if (grossAmount <= 0) return 0L;
        long burn = ComputeMarketBurnFee(grossAmount, feePercent);
        if (burn >= grossAmount) return grossAmount;
        return grossAmount - burn;
    }

    public static long GetSubunitValue(string? rawKey)
    {
        if (!CurrencyAliasResolver.TryResolveCanonicalId(rawKey, out string id)) return 0L;
        var def = All.FirstOrDefault(c => c.Id == id);
        return def?.SubunitValue ?? 0L;
    }

    public static string FormatFlameCrystals(long dustSubunits)
    {
        if (dustSubunits >= SovereignCoreSubunit && dustSubunits % SovereignCoreSubunit == 0)
            return $"{dustSubunits / SovereignCoreSubunit} Core";
        long whole = dustSubunits / CrystalSubunit;
        long frac = Math.Abs(dustSubunits % CrystalSubunit);
        return $"{whole}.{frac:D2} FC";
    }
}

public static class CurrencyAliasResolver
{
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Transmutation"] = FlameCrystalEconomy.IdKindlingMark,
        ["ORB_TRANS"] = FlameCrystalEconomy.IdKindlingMark,
        [FlameCrystalEconomy.IdKindlingMark] = FlameCrystalEconomy.IdKindlingMark,

        ["Alteration"] = FlameCrystalEconomy.IdCinderwakeSpark,
        ["ORB_ALT"] = FlameCrystalEconomy.IdCinderwakeSpark,
        [FlameCrystalEconomy.IdCinderwakeSpark] = FlameCrystalEconomy.IdCinderwakeSpark,

        ["Regal"] = FlameCrystalEconomy.IdAshenSeal,
        ["ORB_REGAL"] = FlameCrystalEconomy.IdAshenSeal,
        [FlameCrystalEconomy.IdAshenSeal] = FlameCrystalEconomy.IdAshenSeal,

        ["Alchemy"] = FlameCrystalEconomy.IdFurnaceBloom,
        ["ORB_ALCH"] = FlameCrystalEconomy.IdFurnaceBloom,
        [FlameCrystalEconomy.IdFurnaceBloom] = FlameCrystalEconomy.IdFurnaceBloom,

        ["Chaos"] = FlameCrystalEconomy.IdSunderingEmber,
        ["ORB_CHAOS"] = FlameCrystalEconomy.IdSunderingEmber,
        [FlameCrystalEconomy.IdSunderingEmber] = FlameCrystalEconomy.IdSunderingEmber,

        ["Exalted"] = FlameCrystalEconomy.IdSovereignBrand,
        ["ORB_EXALT"] = FlameCrystalEconomy.IdSovereignBrand,
        [FlameCrystalEconomy.IdSovereignBrand] = FlameCrystalEconomy.IdSovereignBrand,

        ["FlameDust"] = FlameCrystalEconomy.IdFlameDust,
        [FlameCrystalEconomy.IdFlameDust] = FlameCrystalEconomy.IdFlameDust,
        ["FlameSand"] = FlameCrystalEconomy.IdFlameSand,
        [FlameCrystalEconomy.IdFlameSand] = FlameCrystalEconomy.IdFlameSand,
        ["FlameCrystal"] = FlameCrystalEconomy.IdFlameCrystal,
        [FlameCrystalEconomy.IdFlameCrystal] = FlameCrystalEconomy.IdFlameCrystal,
        ["SovereignFlameCore"] = FlameCrystalEconomy.IdSovereignCore,
        [FlameCrystalEconomy.IdSovereignCore] = FlameCrystalEconomy.IdSovereignCore
    };

    public static bool TryResolveCanonicalId(string? rawKey, out string canonicalId)
    {
        canonicalId = string.Empty;
        if (string.IsNullOrWhiteSpace(rawKey)) return false;
        return Aliases.TryGetValue(rawKey.Trim(), out canonicalId!);
    }

    public static string GetDisplayName(string? rawKey)
    {
        if (TryResolveCanonicalId(rawKey, out string id))
        {
            var match = FlameCrystalEconomy.All.FirstOrDefault(c => c.Id == id);
            if (match != null) return match.DisplayName;
        }
        return rawKey ?? string.Empty;
    }

    public static bool TryResolveLegacyOrb(string? rawKey, out CurrencyOrbType orb)
    {
        orb = default;
        if (!TryResolveCanonicalId(rawKey, out string id)) return false;
        var def = FlameCrystalEconomy.All.FirstOrDefault(c => c.Id == id);
        if (def?.LegacyOrbType is CurrencyOrbType legacy)
        {
            orb = legacy;
            return true;
        }
        return false;
    }
}
