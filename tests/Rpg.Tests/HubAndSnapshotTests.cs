using System.Numerics;
using Rpg.Application.Contracts;
using Rpg.Application.Session;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class HubAndSnapshotTests
{
    [Fact]
    public void Ar04Hub_ExitPortalAndStations_AreWalkableAndClearOfNpcs()
    {
        var session = new GameSessionController();
        session.EnterArea("AR04", tier: 1);
        var inst = session.WorldMap.CurrentMapInstance;
        Assert.NotNull(inst);

        var exit = session.GetExitPortalWorldPosition();
        Assert.NotNull(exit);
        Assert.True(inst!.IsFootprintWalkable(exit!.Value, bossDoorLocked: false),
            $"AR04 exit portal {exit.Value} should be on walkable floor.");

        var tick = GameSnapshotMapper.BuildWorldTick(session, Guid.NewGuid(), Guid.NewGuid(), includeExplored: true);
        var hubNpcs = session.Catalog.Npcs.Values.Where(n => n.AreaId == "AR04").ToList();
        Assert.NotEmpty(hubNpcs);

        foreach (var obj in tick.Interactives.Where(o => o.Id.StartsWith("AR04_", StringComparison.Ordinal)))
        {
            var pos = new Vector2(obj.Position.X, obj.Position.Y);
            Assert.True(inst.IsFootprintWalkable(pos, bossDoorLocked: false),
                $"AR04 station {obj.Id} at {pos} must be walkable.");
            foreach (var npc in hubNpcs)
            {
                float dist = Vector2.Distance(pos, new Vector2(npc.WorldX, npc.WorldY));
                Assert.True(dist >= 2.65f,
                    $"AR04 station {obj.Id} ({pos}) too close to {npc.Id} ({npc.WorldX},{npc.WorldY}): {dist:F2}m.");
            }
        }
    }

    [Fact]
    public void HubBlessingShrine_GrantsPassivePointOnlyOnce()
    {
        var session = new GameSessionController();
        session.EnterArea("AR04", tier: 1);
        int before = session.Progression.TotalPassivePointsEarned;

        Assert.False(session.TryInteractById("SHRINE_HUB_BLESSING", out _)); // too far, moves closer
        Assert.NotNull(session.MoveTargetWorld);
        session.Player.Position = new Vector2(7.5f, -4.5f);
        Assert.True(session.TryInteractById("SHRINE_HUB_BLESSING", out _));
        Assert.Equal(before + 1, session.Progression.TotalPassivePointsEarned);

        // Re-entering AR04 resets map instance but must not grant passive point again
        session.EnterArea("AR04", tier: 1);
        session.Player.Position = new Vector2(7.5f, -4.5f);
        Assert.True(session.TryInteractById("SHRINE_HUB_BLESSING", out _));
        Assert.Equal(before + 1, session.Progression.TotalPassivePointsEarned);
    }

    [Fact]
    public void WorldTickSnapshot_MapsFlaskChargesTrackedQuestAndHazards()
    {
        var session = new GameSessionController();
        session.StartNewCampaignCharacter("Hero", "ASHWALKER_MALE", trueLevel1Starter: true);
        session.Player.ApplyDamage(10f);
        Assert.True(session.TryUseUtilityFlask("Life", 8f));

        var tick = GameSnapshotMapper.BuildWorldTick(session, Guid.NewGuid(), Guid.NewGuid(), includeExplored: true);
        Assert.NotNull(tick.Player.Flasks);
        Assert.Equal(GameSessionController.MaxFlaskCharges - 1, tick.Player.Flasks!["Life"].CurrentCharges);
        Assert.Equal(GameSessionController.MaxFlaskCharges, tick.Player.Flasks["Life"].MaxCharges);
        Assert.NotNull(tick.AudioVfxEvents);
        Assert.NotNull(tick.Player.ActiveStatuses);

        session.EnterArea("AR04", tier: 1);
        session.Player.Position = new Vector2(-2.2f, 3.8f);
        Assert.True(session.TryInteractById("AR04_WELL", out _));
        var refilled = GameSnapshotMapper.BuildWorldTick(session, Guid.NewGuid(), Guid.NewGuid(), includeExplored: false);
        Assert.Equal(GameSessionController.MaxFlaskCharges, refilled.Player.Flasks!["Life"].CurrentCharges);
    }

    [Fact]
    public void TownPortal_RoundTripsBetweenFieldAndHub()
    {
        var session = new GameSessionController();
        session.StartNewCampaignCharacter("Hero", "ASHWALKER_MALE", trueLevel1Starter: true);
        Assert.False(session.TryReturnToHub()); // AR04 locked in fresh Lv.1 starter

        session.UnlockedWaypointIds.Add("AR04");
        session.Player.Position = new Vector2(5f, 1f);
        Assert.True(session.TryReturnToHub());
        Assert.Equal("AR04", session.WorldMap.CurrentArea?.Id);
        Assert.Equal("AR01", session.TownReturnAreaId);

        Assert.True(session.TryReturnFromHubPortal());
        Assert.Equal("AR01", session.WorldMap.CurrentArea?.Id);
        Assert.Null(session.TownReturnAreaId);
    }
}
