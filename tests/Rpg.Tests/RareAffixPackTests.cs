using Rpg.Core.AI;
using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class RareAffixPackTests
{
    [Fact]
    public void RollPack_IsDeterministicForIdenticalSeeds()
    {
        var pool = Pool();
        var first = RareAffixPackRoller.RollPack(pool, new SeededRng(123UL));
        var second = RareAffixPackRoller.RollPack(pool, new SeededRng(123UL));
        Assert.Equal(first.Pack.PackId, second.Pack.PackId);
        Assert.Equal(first.SelectedMods.Select(m => m.Id), second.SelectedMods.Select(m => m.Id));
        Assert.Equal(first.EstimatedEhpMultiplier, second.EstimatedEhpMultiplier);
    }

    [Fact]
    public void RollPack_SelectsDistinctModsAndAtMostOneControlImmune()
    {
        var pool = Pool().Concat(new[]
        {
            Mod("CONTROL_1", MonsterModScope.ControlImmune),
            Mod("CONTROL_2", MonsterModScope.ControlImmune),
            Mod("CONTROL_3", MonsterModScope.ControlImmune)
        }).ToArray();
        var result = RareAffixPackRoller.RollPack(pool, new SeededRng(5UL), 10);
        Assert.Equal(result.SelectedMods.Count, result.SelectedMods.Select(m => m.Id).Distinct().Count());
        Assert.InRange(result.SelectedMods.Count(m => m.Scope == MonsterModScope.ControlImmune), 0, 1);
    }

    [Fact]
    public void RollPack_RespectsEhpCap()
    {
        var result = RareAffixPackRoller.RollPack(Pool(), new SeededRng(77UL), 10);
        Assert.True(result.EstimatedEhpMultiplier <= result.Pack.MaxEhpMultiplierCap);
        Assert.True(result.EstimatedEhpMultiplier <= 2.2f);
    }

    [Fact]
    public void DefaultPacks_HaveValidTelegraphsAndCounterplayKeys()
    {
        Assert.Equal(6, RareAffixPackCatalog.DefaultPacks.Count);
        foreach (var pack in RareAffixPackCatalog.DefaultPacks)
        {
            Assert.Matches("^#[0-9A-Fa-f]{6}$", pack.TelegraphColorHex);
            Assert.False(string.IsNullOrWhiteSpace(pack.CounterplayHintKey));
        }
    }

    private static MonsterModData[] Pool() =>
    [
        Mod("DEFENSE", MonsterModScope.Defensive),
        Mod("OFFENSE", MonsterModScope.Offensive),
        Mod("AURA", MonsterModScope.Aura),
        Mod("ON_HIT", MonsterModScope.OnHit),
        Mod("DEATH", MonsterModScope.OnDeath)
    ];

    private static MonsterModData Mod(string id, MonsterModScope scope) => new()
    {
        Id = id,
        Scope = scope,
        Weight = 1,
        Modifiers = [new Modifier { Id = $"{id}_HEALTH", Type = ModifierType.Health, Value = 0.1f }]
    };
}
