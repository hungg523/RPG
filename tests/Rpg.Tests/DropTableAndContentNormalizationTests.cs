using Rpg.Content;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Xunit;

namespace Rpg.Tests;

public sealed class DropTableAndContentNormalizationTests
{
    [Fact]
    public void DropTableResolver_NestedTableRef_IsDeterministic_AndGatesMythicComponents()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var ctxLow = new ResolvedDropContext("MON001", "NormalMonster", AreaLevel: 5, EndgameTier: 0, IsFirstKill: false, AllowMythic: false);
        var ctxBoss = new ResolvedDropContext("B01", "Boss", AreaLevel: 20, EndgameTier: 4, IsFirstKill: true, AllowMythic: true);

        var low1 = DropTableResolver.ResolveTable(DropTableCatalogFactory.IdMonsterBoss, catalog.DropTables, ctxLow, new SeededRng(12345));
        var low2 = DropTableResolver.ResolveTable(DropTableCatalogFactory.IdMonsterBoss, catalog.DropTables, ctxLow, new SeededRng(12345));
        Assert.Equal(low1.Currencies, low2.Currencies);
        Assert.Equal(low1.Components, low2.Components);
        Assert.DoesNotContain(low1.Components, c => c.ComponentId is "CMP007" or "CMP008");

        var bossRes = DropTableResolver.ResolveTable(DropTableCatalogFactory.IdMonsterBoss, catalog.DropTables, ctxBoss, new SeededRng(777));
        Assert.Single(bossRes.UniqueIds);
        Assert.Equal(3, bossRes.BaseItemOrRarityRolls.Count);
        Assert.Single(bossRes.GemIds);
        Assert.Equal(2, bossRes.Currencies.Sum(c => c.Count));
        Assert.True(bossRes.Components.Sum(c => c.Count) >= 1);
        Assert.NotEmpty(bossRes.AshmarkedRelicIds);

        // Verify mythic component stays excluded across 300 rolls at areaLevel 5
        var rng = new SeededRng(99);
        var compTable = catalog.DropTables[DropTableCatalogFactory.IdComponentPool];
        for (int i = 0; i < 300; i++)
        {
            string? cid = DropTableResolver.RollComponentFromTable(compTable, areaLevel: 5, allowMythic: false, rng);
            Assert.NotNull(cid);
            Assert.DoesNotContain(cid, new[] { "CMP007", "CMP008" });
        }
    }

    [Fact]
    public void DropTableResolver_TierScalingIncreasesHighTierCurrencyRate()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var table = catalog.DropTables[DropTableCatalogFactory.IdCurrencyPool];
        var rng0 = new SeededRng(5050);
        var rng10 = new SeededRng(5050);
        int highT0 = 0, highT10 = 0;
        for (int i = 0; i < 500; i++)
        {
            if (DropTableResolver.RollCurrencyFromTable(table, 0, rng0) is CurrencyOrbType.Chaos or CurrencyOrbType.Exalted) highT0++;
            if (DropTableResolver.RollCurrencyFromTable(table, 10, rng10) is CurrencyOrbType.Chaos or CurrencyOrbType.Exalted) highT10++;
        }
        Assert.True(highT10 > highT0, $"Expected T10 high-currency count ({highT10}) > T0 ({highT0}).");
    }

    [Fact]
    public void ContentValidator_RejectsCyclicDropTableRefs_AndBrokenRefs()
    {
        var reg = SliceCatalogFactory.CreateSliceCatalog();
        reg.DropTables["DRP_CYCLE_A"] = new DropTableV2("DRP_CYCLE_A", "A", Pools:
        [
            new DropPoolDef("P_A", DropPoolMode.GuaranteedAll, Entries: [new(DropEntryKind.TableRef, "DRP_CYCLE_B")])
        ]);
        reg.DropTables["DRP_CYCLE_B"] = new DropTableV2("DRP_CYCLE_B", "B", Pools:
        [
            new DropPoolDef("P_B", DropPoolMode.GuaranteedAll, Entries: [new(DropEntryKind.TableRef, "DRP_CYCLE_A")])
        ]);
        var report = ContentValidator.Validate(reg, strictSliceCounts: true);
        Assert.False(report.L3SemanticPassed);
        Assert.Contains(report.Errors, e => e.Contains("DropTable cycle detected", StringComparison.OrdinalIgnoreCase));

        reg.DropTables.Remove("DRP_CYCLE_A");
        reg.DropTables.Remove("DRP_CYCLE_B");
        reg.DropTables["DRP_BROKEN"] = new DropTableV2("DRP_BROKEN", "Broken", Pools:
        [
            new DropPoolDef("P_X", DropPoolMode.GuaranteedAll, Entries: [new(DropEntryKind.TableRef, "DRP_DOES_NOT_EXIST")])
        ]);
        var report2 = ContentValidator.Validate(reg, strictSliceCounts: true);
        Assert.False(report2.L2CrossRefPassed);
        Assert.Contains(report2.Errors, e => e.Contains("DRP_DOES_NOT_EXIST", StringComparison.Ordinal));
    }

    [Fact]
    public void ContentJsonSerializer_RoundTripsDropTablesAndCurrencies()
    {
        var original = SliceCatalogFactory.CreateSliceCatalog();
        string tempDir = Path.Combine(Path.GetTempPath(), $"arpg_drp_test_{Guid.NewGuid():N}");
        try
        {
            ContentJsonSerializer.ExportCatalogToDirectory(original, tempDir);
            var reloaded = ContentJsonSerializer.LoadFromDirectory(tempDir);

            Assert.Equal(original.DropTables.Count, reloaded.DropTables.Count);
            Assert.Equal(original.Currencies.Count, reloaded.Currencies.Count);
            Assert.Contains(DropTableCatalogFactory.IdMonsterBoss, reloaded.DropTables.Keys);
            Assert.Contains(FlameCrystalEconomy.IdFlameCrystal, reloaded.Currencies.Keys);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }
}
