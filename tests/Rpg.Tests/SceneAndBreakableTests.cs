using Rpg.Application.Contracts;
using Rpg.Application.Session;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class SceneAndBreakableTests
{
    [Theory]
    [InlineData("AR10", "frost")]
    [InlineData("AR12", "fen")]
    [InlineData("AR13", "chasm")]
    [InlineData("AR05", "glass_march")]
    [InlineData("AR14", "glass_march")]
    [InlineData("AR08", "spear_pass")]
    [InlineData("AR11", "spear_pass")]
    public void BuildMapTerrain_ExportsScenesAndBiome(string areaId, string biome)
    {
        var session = new GameSessionController(seed: 937UL);
        session.EnterArea(areaId, tier: 1);
        var snapshot = GameSnapshotMapper.BuildMapTerrain(session);
        Assert.Equal(biome, snapshot.BiomeProfile);
        Assert.NotNull(snapshot.Scenes);
        Assert.NotEmpty(snapshot.Scenes!);
        Assert.All(snapshot.Scenes!, s => Assert.Equal(biome, s.BiomeProfile));
    }

    [Fact]
    public void BuildWorldTick_ExportsBreakablesAndClickingShattersNearbyOne()
    {
        var session = new GameSessionController(seed: 1037UL);
        session.EnterArea("AR02", tier: 1);
        var br = session.WorldMap.CurrentMapInstance!.Breakables.First();
        var tick = GameSnapshotMapper.BuildWorldTick(session, Guid.NewGuid(), Guid.NewGuid(), false);
        Assert.Contains(tick.Breakables!, b => b.Id == br.Id && !b.IsBroken);
        long dust = session.FlameDustBalance;
        Assert.True(session.TryInteractWorldObjectAt(br.Position, out _, radiusMeters: 1.5f));
        Assert.True(br.IsBroken);
        Assert.InRange(session.FlameDustBalance - dust, 4, 12);
    }

    [Fact]
    public void ImpactShattersBreakableAndAwardsDust()
    {
        var session = new GameSessionController(seed: 2037UL);
        session.EnterArea("AR02", tier: 1);
        var br = session.WorldMap.CurrentMapInstance!.Breakables.First();
        long dust = session.FlameDustBalance;
        var slot = session.SkillBar.Keys.First();
        session.CastSlotSkillAtTarget(slot, br.Position, standStill: true);
        Assert.True(br.IsBroken);
        Assert.InRange(session.FlameDustBalance - dust, 4, 12);
    }
}


