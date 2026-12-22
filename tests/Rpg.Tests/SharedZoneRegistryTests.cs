using System.Numerics;
using Rpg.Application.Party;
using Xunit;

namespace Rpg.Tests;

public sealed class SharedZoneRegistryTests
{
    private static readonly Guid PartyId = Guid.NewGuid();
    private static readonly Guid LeaderId = Guid.NewGuid();

    [Fact]
    public void Revisions_AreMonotonic_AndRejectStaleSnapshots()
    {
        var registry = new SharedZoneRegistry();
        Assert.True(registry.TryPublishMonsters(PartyId, "global", "forest", LeaderId, [], out var first));
        Assert.True(registry.TryPublishMonsters(PartyId, "global", "forest", LeaderId, [], out var second));
        Assert.Equal(first + 1, second);
        Assert.False(registry.TryPublishMonstersAtRevision(PartyId, "global", "forest", LeaderId, first, []));
        Assert.True(registry.TryPublishMonstersAtRevision(PartyId, "global", "forest", LeaderId, second + 1, []));
    }

    [Fact]
    public void ExpiredSnapshot_ReturnsNull()
    {
        var registry = new SharedZoneRegistry(TimeSpan.FromMilliseconds(1));
        registry.TryPublishMonsters(PartyId, "global", "forest", LeaderId, [], out _);
        Thread.Sleep(10);
        Assert.Null(registry.GetMonsters(PartyId, "global", "forest", LeaderId));
    }

    [Fact]
    public void ChannelAndAreaKeys_AreCaseInsensitive()
    {
        var registry = new SharedZoneRegistry();
        registry.TryPublishMonsters(PartyId, "Global", "Forest", LeaderId, [], out _);
        Assert.NotNull(registry.GetMonsters(PartyId, "gLOBAL", "fOREST", LeaderId));
        Assert.Equal(new SharedZoneKey("Global", "Forest", LeaderId), new SharedZoneKey("global", "forest", LeaderId));
    }

    [Fact]
    public async Task ConcurrentClaims_HaveExactlyOneWinner()
    {
        var registry = new SharedZoneRegistry();
        var loot = registry.RegisterSharedLoot(PartyId, "global", "forest", "Sword", "Rare", 0, 0);
        var results = await Task.WhenAll(Enumerable.Range(0, 16).Select(index => Task.Run(() =>
            registry.TryClaimLoot(PartyId, loot.LootId, Guid.NewGuid(), out _))));
        Assert.Single(results, result => result);
    }

    [Fact]
    public void ShareRadius_IncludesBoundary()
    {
        Assert.True(SharedZoneRegistry.IsWithinShareRadius(Vector2.Zero, new Vector2(39.9f, 0)));
        Assert.True(SharedZoneRegistry.IsWithinShareRadius(Vector2.Zero, new Vector2(40, 0)));
        Assert.False(SharedZoneRegistry.IsWithinShareRadius(Vector2.Zero, new Vector2(40.1f, 0)));
    }

    [Fact]
    public void ClearParty_RemovesSnapshotsAndLoot()
    {
        var registry = new SharedZoneRegistry();
        registry.TryPublishMonsters(PartyId, "global", "forest", LeaderId, [], out _);
        registry.RegisterSharedLoot(PartyId, "global", "forest", "Sword", "Rare", 0, 0);
        registry.ClearParty(PartyId);
        Assert.Equal(0, registry.ActiveZoneCount);
        Assert.Null(registry.GetMonsters(PartyId, "global", "forest", LeaderId));
        Assert.Empty(registry.GetUnclaimedLoot(PartyId, "global", "forest"));
    }
}
