using System.Reflection;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class EndlessSpireTests
{
    [Fact]
    public void G5_FloorGeneration_IsDeterministicPerRunSeedAndFloor()
    {
        Assert.Equal(EndlessSpireEngine.GenerateFloor(4242, 12), EndlessSpireEngine.GenerateFloor(4242, 12));

        // Consecutive floors of one run get distinct seeds, so layout/rolls cannot alias floor-to-floor.
        var floorSeeds = Enumerable.Range(1, 250).Select(floor => EndlessSpireEngine.GenerateFloor(4242, floor).FloorSeed).ToList();
        Assert.Equal(250, floorSeeds.Distinct().Count());

        // A different run seed reshuffles the same floor.
        Assert.NotEqual(EndlessSpireEngine.GenerateFloor(4242, 12).FloorSeed, EndlessSpireEngine.GenerateFloor(4243, 12).FloorSeed);
    }

    [Fact]
    public void G5_FloorGeneration_IsPureAcrossCallOrder()
    {
        var expected = EndlessSpireEngine.GenerateFloor(2024, 37);
        for (int i = 1; i <= 50; i++) EndlessSpireEngine.GenerateFloor((ulong)i, i);
        Assert.Equal(expected, EndlessSpireEngine.GenerateFloor(2024, 37));
    }

    [Fact]
    public void G5_FloorOne_BaseScalingAndFloorNumberClamp()
    {
        var first = EndlessSpireEngine.GenerateFloor(9, 1);
        Assert.Equal(1, first.FloorNumber);
        Assert.Equal(20, first.EffectiveMonsterLevel);
        Assert.Equal(1f, first.HpMultiplier);
        Assert.Equal(1f, first.DamageMultiplier);
        Assert.Equal(1, first.MapModifierCount);
        Assert.False(first.IsBossMilestone);
        Assert.Null(first.MilestoneBossId);
        Assert.Equal(1, first.RewardComponentCount);

        Assert.Equal(1, EndlessSpireEngine.GenerateFloor(9, 0).FloorNumber);
        Assert.Equal(first.FloorSeed, EndlessSpireEngine.GenerateFloor(9, 0).FloorSeed);
        Assert.Equal(1, EndlessSpireEngine.GenerateFloor(9, -25).FloorNumber);
    }

    [Fact]
    public void G5_MidFloor_ScalingFormulas()
    {
        var floor21 = EndlessSpireEngine.GenerateFloor(11, 21);
        Assert.Equal(60, floor21.EffectiveMonsterLevel);
        Assert.Equal(3.4f, floor21.HpMultiplier, 3);
        Assert.Equal(1.8f, floor21.DamageMultiplier, 3);
        Assert.Equal(3, floor21.MapModifierCount);
        Assert.False(floor21.IsBossMilestone);
        Assert.Equal(5, floor21.RewardComponentCount);

        var floor31 = EndlessSpireEngine.GenerateFloor(11, 31);
        Assert.Equal(80, floor31.EffectiveMonsterLevel);
        Assert.Equal(4, floor31.MapModifierCount);
        Assert.Equal(7, floor31.RewardComponentCount);

        // Monotonic difficulty with hard caps, floor 1..400.
        float hp = 0f;
        float damage = 0f;
        for (int floor = 1; floor <= 400; floor++)
        {
            var cfg = EndlessSpireEngine.GenerateFloor(7, floor);
            Assert.True(cfg.HpMultiplier >= hp);
            Assert.True(cfg.DamageMultiplier >= damage);
            hp = cfg.HpMultiplier;
            damage = cfg.DamageMultiplier;
        }
    }

    [Fact]
    public void G5_DeepFloors_ScalingCaps()
    {
        var deep = EndlessSpireEngine.GenerateFloor(31337, 500);
        Assert.Equal(500, deep.FloorNumber);
        Assert.Equal(100, deep.EffectiveMonsterLevel);
        Assert.Equal(12f, deep.HpMultiplier);
        Assert.Equal(4f, deep.DamageMultiplier);
        Assert.Equal(4, deep.MapModifierCount);
        Assert.Equal(1 + 500 / 5 + 2, deep.RewardComponentCount);
    }

    [Fact]
    public void G5_BossMilestones_EveryFifthFloorPickFromSeededPool()
    {
        foreach (int floor in new[] { 5, 10, 15, 20, 25 })
        {
            var cfg = EndlessSpireEngine.GenerateFloor(77, floor);
            Assert.True(cfg.IsBossMilestone);
            Assert.NotNull(cfg.MilestoneBossId);
            Assert.Contains(cfg.MilestoneBossId, EndlessSpireEngine.DefaultBossPool);
            Assert.Equal(cfg.MilestoneBossId, EndlessSpireEngine.GenerateFloor(77, floor).MilestoneBossId);
            Assert.Equal(1 + floor / 5 + 2, cfg.RewardComponentCount);
        }

        for (int floor = 1; floor <= 12; floor++)
        {
            if (floor % 5 == 0) continue;
            var cfg = EndlessSpireEngine.GenerateFloor(77, floor);
            Assert.False(cfg.IsBossMilestone);
            Assert.Null(cfg.MilestoneBossId);
            Assert.Equal(1 + floor / 5, cfg.RewardComponentCount);
        }
    }

    [Fact]
    public void G5_BossPoolOverride_RespectedAndFallsBackToDefault()
    {
        string[] custom = ["CUST_A", "CUST_B"];
        for (int floor = 5; floor <= 60; floor += 5)
        {
            var picked = EndlessSpireEngine.GenerateFloor(3, floor, custom).MilestoneBossId;
            Assert.NotNull(picked);
            Assert.Contains(picked, custom);
            Assert.DoesNotContain(picked, EndlessSpireEngine.DefaultBossPool);
        }

        Assert.NotNull(EndlessSpireEngine.GenerateFloor(3, 5, []).MilestoneBossId);
    }

    [Fact]
    public void G5_RunState_ProgressionAbandonAndCeilingRestore()
    {
        var run = new EndlessSpireRunState();
        Assert.False(run.IsActive);
        Assert.Equal(0, run.HighestFloorCleared);
        run.CompleteCurrentFloor();
        Assert.Equal(0, run.CurrentFloor);

        run.StartRun(555);
        Assert.True(run.IsActive);
        Assert.Equal(555UL, run.RunSeed);
        Assert.Equal(1, run.CurrentFloor);

        for (int i = 0; i < 5; i++) run.CompleteCurrentFloor();
        Assert.Equal(6, run.CurrentFloor);
        Assert.Equal(5, run.HighestFloorCleared);
        Assert.Equal(6, EndlessSpireEngine.GenerateFloor(run.RunSeed, run.CurrentFloor).FloorNumber);

        run.AbandonRun();
        Assert.False(run.IsActive);
        run.CompleteCurrentFloor();
        Assert.Equal(6, run.CurrentFloor);
        Assert.Equal(5, run.HighestFloorCleared);

        run.RestoreHighestFloor(12);
        Assert.Equal(12, run.HighestFloorCleared);
        run.RestoreHighestFloor(3);
        Assert.Equal(12, run.HighestFloorCleared);
        run.RestoreHighestFloor(-10);
        Assert.Equal(12, run.HighestFloorCleared);

        run.StartRun(999, startFloor: 13);
        Assert.True(run.IsActive);
        Assert.Equal(999UL, run.RunSeed);
        Assert.Equal(13, run.CurrentFloor);
        Assert.Equal(12, run.HighestFloorCleared);

        run.StartRun(999, startFloor: -4);
        Assert.Equal(1, run.CurrentFloor);
    }

    [Fact]
    public void G5_FogCapture_FormatsDedupesAndSortsDeterministically()
    {
        Assert.Equal("3,-4", ZoneFogPersistence.FormatCellKey(3, -4));
        Assert.Equal("0,0", ZoneFogPersistence.FormatCellKey(0, 0));

        var cells = new[] { (X: 10, Y: 0), (X: 2, Y: 5), (X: 10, Y: 0), (X: 2, Y: 1) };
        var snapshot = ZoneFogPersistence.CaptureFog("ZONE_A", isTown: false, cells);
        Assert.Equal("ZONE_A", snapshot.ZoneId);
        Assert.False(snapshot.IsTown);
        Assert.Equal(new[] { "2,1", "2,5", "10,0" }, snapshot.ExploredCellKeys);

        // Input order must not leak into the snapshot, so save files stay byte-stable.
        var reordered = new[] { (X: 2, Y: 1), (X: 10, Y: 0), (X: 10, Y: 0), (X: 2, Y: 5) };
        Assert.Equal(snapshot.ExploredCellKeys, ZoneFogPersistence.CaptureFog("ZONE_A", false, reordered).ExploredCellKeys);
        Assert.Empty(ZoneFogPersistence.CaptureFog("ZONE_B", true, []).ExploredCellKeys);
    }

    [Fact]
    public void G5_FogRoundTrip_ExportRestoreAndTownPreReveal()
    {
        var town = ZoneFogPersistence.CaptureFog("TOWN", isTown: true, [(0, 0), (1, 0)]);
        var field = ZoneFogPersistence.CaptureFog("FIELD", isTown: false, [(5, 5), (5, 6), (-2, 3)]);
        var snapshots = new Dictionary<string, ZoneFogSnapshot> { ["FIELD"] = field, ["TOWN"] = town };

        var exported = ZoneFogPersistence.ExportFogMap(snapshots);
        Assert.Equal(new[] { "FIELD", "TOWN" }, exported.Keys.ToArray());
        Assert.Equal(field.ExploredCellKeys, exported["FIELD"]);
        Assert.Equal(town.ExploredCellKeys, exported["TOWN"]);

        var restoredField = ZoneFogPersistence.RestoreExploredCells(field);
        Assert.Equal(3, restoredField.Count);
        Assert.Contains((-2, 3), restoredField);
        Assert.Contains((5, 5), restoredField);
        Assert.Contains((5, 6), restoredField);
        Assert.DoesNotContain((5, 7), restoredField);
        Assert.Equal(new[] { "-2,3", "5,5", "5,6" }, restoredField
            .OrderBy(cell => cell.X)
            .ThenBy(cell => cell.Y)
            .Select(cell => ZoneFogPersistence.FormatCellKey(cell.X, cell.Y)));

        var restoredTown = ZoneFogPersistence.RestoreFogCells(exported["TOWN"]);
        Assert.Equal(2, restoredTown.Count);
        Assert.Contains((0, 0), restoredTown);
        Assert.Contains((1, 0), restoredTown);

        Assert.True(ZoneFogPersistence.ShouldRevealAll(town));
        Assert.False(ZoneFogPersistence.ShouldRevealAll(field));
        Assert.Empty(ZoneFogPersistence.RestoreFogCells(null));
        Assert.Empty(ZoneFogPersistence.ExportFogMap(new Dictionary<string, ZoneFogSnapshot>()));
    }

    [Fact]
    public void G5_FogRestore_SkipsMalformedKeysWithoutThrowing()
    {
        var dirty = new ZoneFogSnapshot("ZONE_C", false, ["1,2", "3", "", "   ", "x,y", "4,5,6", " 7 , 8 ", "-9,-10"]);
        var restored = ZoneFogPersistence.RestoreExploredCells(dirty);
        Assert.Equal(3, restored.Count);
        Assert.Contains((1, 2), restored);
        Assert.Contains((7, 8), restored);
        Assert.Contains((-9, -10), restored);
        Assert.Single(ZoneFogPersistence.RestoreFogCells(dirty.ExploredCellKeys.Take(6).ToList()));
        Assert.Empty(ZoneFogPersistence.RestoreFogCells([]));
    }

    [Fact]
    public void G5_SpireSurface_HasNoCurrencyFeesAndNoCalendarTypes()
    {
        string[] bannedNames = ["gold", "shard", "coin", "currency", "fee", "price", "cost", "season", "ticket"];
        var bannedTypes = new[] { typeof(DateTime), typeof(DateTimeOffset), typeof(DateOnly), typeof(TimeOnly) };
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        foreach (Type type in new[]
                 {
                     typeof(SpireFloorConfig), typeof(EndlessSpireEngine), typeof(EndlessSpireRunState),
                     typeof(ZoneFogSnapshot), typeof(ZoneFogPersistence)
                 })
        {
            foreach (string member in type.GetMembers(flags).Select(m => m.Name).Distinct(StringComparer.Ordinal))
                foreach (string token in bannedNames)
                    Assert.False(member.Contains(token, StringComparison.OrdinalIgnoreCase), $"{type.Name}.{member} breaks D-N05 / D-T03 ({token}).");

            foreach (PropertyInfo property in type.GetProperties(flags))
                Assert.DoesNotContain(property.PropertyType, bannedTypes);

            foreach (MethodInfo method in type.GetMethods(flags))
            {
                Assert.DoesNotContain(method.ReturnType, bannedTypes);
                foreach (ParameterInfo parameter in method.GetParameters())
                    Assert.DoesNotContain(parameter.ParameterType, bannedTypes);
            }
        }
    }
}
