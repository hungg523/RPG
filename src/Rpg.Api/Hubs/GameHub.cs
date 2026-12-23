using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Rpg.Api.Auth;
using Rpg.Api.Services;
using Rpg.Application.Channels;

namespace Rpg.Api.Hubs;

[Authorize]
public sealed class GameHub : Hub
{
    private const string InstanceKey = "ActiveInstanceId";
    private const string ChannelKey = "ActiveChannelId";

    private readonly GameInstanceManager _instances;
    private readonly ChannelDirectory _channels;
    private readonly PartyCombatCoordinator _partyCombat;
    private readonly ILogger<GameHub> _logger;

    public GameHub(
        GameInstanceManager instances,
        ChannelDirectory channels,
        PartyCombatCoordinator partyCombat,
        ILogger<GameHub> logger)
    {
        _instances = instances;
        _channels = channels;
        _partyCombat = partyCombat;
        _logger = logger;
    }

    public static string GroupName(Guid instanceId) => $"instance:{instanceId:N}";
    public static string ChannelGroupName(string channelId) => $"channel:{channelId.Trim().ToLowerInvariant()}";
    public static string UserGroupName(Guid userId) => $"user:{userId:N}";

    public async Task JoinInstance(Guid instanceId)
    {
        var userId = Context.User?.GetRequiredUserId()
            ?? throw new HubException("Unauthorized.");

        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            throw new HubException(owned.ErrorMessage);

        bool alreadyJoinedSame = Context.Items.TryGetValue(InstanceKey, out var prevObj) && prevObj is Guid prevId && prevId == instanceId;
        if (prevObj is Guid otherId && otherId != instanceId)
        {
            await LeaveInstance(otherId);
        }

        var actor = owned.Value;
        Context.Items[InstanceKey] = instanceId;
        _instances.RegisterConnection(instanceId, Context.ConnectionId);
        Context.Items[ChannelKey] = actor.ChannelId;
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(instanceId));
        await Groups.AddToGroupAsync(Context.ConnectionId, ChannelGroupName(actor.ChannelId));
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroupName(userId));
        if (!alreadyJoinedSame)
        {
            actor.OnClientConnected();
        }

        var initial = await actor.ExecuteAsync(session => actor.BuildCurrentSnapshots(session, includeExplored: true));
        await Clients.Caller.SendAsync("MapTerrain", initial.Map);
        await Clients.Caller.SendAsync("WorldTick", initial.Tick);
    }

    public async Task SyncChannelGroup(Guid instanceId)
    {
        var userId = Context.User?.GetRequiredUserId() ?? throw new HubException("Unauthorized.");
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        string nextChannel = owned.Value.ChannelId;
        if (Context.Items.TryGetValue(ChannelKey, out var prevChObj) && prevChObj is string prevCh &&
            !string.IsNullOrWhiteSpace(prevCh) && !prevCh.Equals(nextChannel, StringComparison.OrdinalIgnoreCase))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, ChannelGroupName(prevCh));
        }

        Context.Items[ChannelKey] = nextChannel;
        await Groups.AddToGroupAsync(Context.ConnectionId, ChannelGroupName(nextChannel));
    }

    public async Task SendChat(Guid instanceId, string message, string scope = "Channel")
    {
        var userId = Context.User?.GetRequiredUserId() ?? throw new HubException("Unauthorized.");
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var actor = owned.Value;
        var sender = await actor.ExecuteAsync(s => (
            Name: s.Player.Name,
            Archetype: s.ActiveBuildArchetype,
            AreaId: s.WorldMap.CurrentArea?.Id ?? "AR01"));

        if (string.Equals(scope, "Party", StringComparison.OrdinalIgnoreCase))
        {
            var party = _partyCombat.Directory.GetPartyForCharacter(actor.CharacterId);
            if (party == null) return;
            string clean = (message ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(clean)) return;
            if (clean.Length > 240) clean = clean[..240];
            var partyMsg = new ChannelChatMessageDto(
                Guid.NewGuid(),
                actor.ChannelId,
                "Party",
                sender.AreaId,
                actor.CharacterId,
                sender.Name,
                sender.Archetype,
                clean,
                DateTimeOffset.UtcNow);
            foreach (var member in party.Members)
            {
                await Clients.Group(UserGroupName(member.UserId)).SendAsync("ChatMessage", partyMsg);
            }
            return;
        }

        var recorded = _channels.RecordChat(
            actor.ChannelId, scope, sender.AreaId, actor.CharacterId, sender.Name, sender.Archetype, message);
        if (recorded == null) return;

        await Clients.Group(ChannelGroupName(actor.ChannelId)).SendAsync("ChatMessage", recorded);
    }

    public async Task LeaveInstance(Guid instanceId)
    {
        if (!Context.Items.TryGetValue(InstanceKey, out var activeObj) || activeObj is not Guid activeId || activeId != instanceId)
            return;

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(instanceId));
        _instances.UnregisterConnection(instanceId, Context.ConnectionId);
        if (Context.Items.TryGetValue(ChannelKey, out var chObj) && chObj is string chId && !string.IsNullOrWhiteSpace(chId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, ChannelGroupName(chId));
        }
        if (Context.User != null && Context.User.TryGetUserId(out var userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroupName(userId));
            var owned = _instances.GetOwnedActor(userId, instanceId);
            if (owned.Success && owned.Value != null)
            {
                owned.Value.OnClientDisconnected();
                if (owned.Value.ConnectedClients == 0)
                {
                    _channels.LeaveChannel(owned.Value.CharacterId);
                    _instances.FieldZones.DetachCharacter(owned.Value.CharacterId);
                }
                if (owned.Value.IsDirty || owned.Value.ConnectedClients == 0)
                {
                    try { await _instances.CheckpointSaveAsync(instanceId, "disconnect", forceImmediate: true); }
                    catch (Exception ex) { _logger.LogWarning(ex, "Disconnect checkpoint failed for instance {InstanceId}.", instanceId); }
                }
            }
        }
        Context.Items.Remove(InstanceKey);
        Context.Items.Remove(ChannelKey);
    }

    public async Task MoveTo(Guid instanceId, float x, float y)
    {
        var userId = Context.User?.GetRequiredUserId() ?? throw new HubException("Unauthorized.");
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var navScreen = await owned.Value.ExecuteAsync(session =>
        {
            var pt = new System.Numerics.Vector2(x, y);
            string? nav = null;
            if (!session.TryPickupGroundLootAt(pt) &&
                !session.TryInteractWorldObjectAt(pt, out nav) &&
                !session.TryUseExitPortalAt(pt))
            {
                session.MoveTargetWorld = pt;
            }
            owned.Value.MarkDirty();
            return nav;
        });

        if (!string.IsNullOrEmpty(navScreen))
        {
            await Clients.Caller.SendAsync("NavigateScreen", navScreen);
        }
    }

    public async Task ForceMove(Guid instanceId, float x, float y)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        await owned.Value.ExecuteAsync(session =>
        {
            session.MoveTargetWorld = new System.Numerics.Vector2(x, y);
            owned.Value.MarkDirty();
            return true;
        });
    }

    public async Task QuickInteract(Guid instanceId, string minLootRarity = "Common", string? lootFilterMode = null)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var parsedRarity = Enum.TryParse<Rpg.Core.Items.ItemRarity>(minLootRarity, ignoreCase: true, out var r)
            ? r
            : Rpg.Core.Items.ItemRarity.Common;

        var navScreen = await owned.Value.ExecuteAsync(session =>
        {
            string? nav = null;
            if (!session.TryPickupNearestLoot(Rpg.Core.Common.RuntimeConfig.GroundLootPickupRangeMeters, parsedRarity, lootFilterMode) &&
                !session.TryInteractWorldObjectAt(session.Player.Position, out nav, Rpg.Core.Common.RuntimeConfig.WorldInteractRangeMeters))
            {
                session.TryUseExitPortalAt(session.Player.Position, Rpg.Core.Common.RuntimeConfig.WorldInteractRangeMeters);
            }
            owned.Value.MarkDirty();
            return nav;
        });

        if (!string.IsNullOrEmpty(navScreen))
        {
            await Clients.Caller.SendAsync("NavigateScreen", navScreen);
        }
    }

    public async Task CastSkill(Guid instanceId, int slotIndex, float? targetX, float? targetY)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        await _partyCombat.HandlePartyCastSkillAsync(owned.Value, slotIndex, targetX, targetY);
    }

    public Task<long> Ping(long clientTimestampMs) => Task.FromResult(clientTimestampMs);

    public async Task PickupLoot(Guid instanceId, Guid itemInstanceId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var actor = owned.Value;
        if (actor.ActiveFieldZoneId is { } zoneId && _instances.FieldZones.GetZoneById(zoneId) is { } zone)
        {
            var claimed = await zone.ExecuteAsync(session => { int i = session.GroundLoot.FindIndex(g => g.Item.InstanceId == itemInstanceId); if (i < 0) return (Rpg.Core.Items.ItemInstance?)null; var item = session.GroundLoot[i].Item; session.GroundLoot.RemoveAt(i); return item; });
            if (claimed != null) await actor.ExecuteAsync(session => { session.Inventory.TryAddItem(claimed); actor.MarkDirty(); return true; });
            return;
        }
        await owned.Value.ExecuteAsync(session =>
        {
            session.TryPickupGroundLootById(itemInstanceId);
            owned.Value.MarkDirty();
            return true;
        });
    }

    public async Task InteractObject(Guid instanceId, string interactiveId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var zone = owned.Value.ActiveFieldZoneId is { } zoneId ? _instances.FieldZones.GetZoneById(zoneId) : null;
        if (zone != null) { await zone.ExecuteAsync(session => { session.TryInteractById(interactiveId, out _); return true; }); return; }
        var navScreen = await owned.Value.ExecuteAsync(session =>
        {
            session.TryInteractById(interactiveId, out var nav);
            owned.Value.MarkDirty();
            return nav;
        });

        if (!string.IsNullOrEmpty(navScreen))
        {
            await Clients.Caller.SendAsync("NavigateScreen", navScreen);
        }
    }

    public async Task UseExitPortal(Guid instanceId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        await owned.Value.ExecuteAsync(session =>
        {
            var exit = session.GetExitPortalWorldPosition();
            if (!exit.HasValue) return false;
            float distSq = System.Numerics.Vector2.DistanceSquared(session.Player.Position, exit.Value);
            if (distSq > 4.2f * 4.2f)
            {
                session.MoveTargetWorld = exit.Value;
                return false;
            }
            bool used = session.TryUseExitPortalAt(exit.Value, 3.0f);
            if (used) owned.Value.MarkDirty();
            return used;
        });
    }

    public async Task ReturnToHub(Guid instanceId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var snap = await owned.Value.ExecuteAsync(session =>
        {
            bool ok = session.TryReturnToHub();
            if (!ok) return ((Rpg.Application.Contracts.MapTerrainSnapshot Map, Rpg.Application.Contracts.WorldTickSnapshot Tick)?)null;
            owned.Value.MarkDirty();
            return owned.Value.BuildCurrentSnapshots(session, includeExplored: true);
        });
        if (snap.HasValue)
        {
            await Clients.Caller.SendAsync("MapTerrain", snap.Value.Map);
            await Clients.Caller.SendAsync("WorldTick", snap.Value.Tick);
        }
    }

    public async Task ReturnFromHubPortal(Guid instanceId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        var snap = await owned.Value.ExecuteAsync(session =>
        {
            bool ok = session.TryReturnFromHubPortal();
            if (!ok) return ((Rpg.Application.Contracts.MapTerrainSnapshot Map, Rpg.Application.Contracts.WorldTickSnapshot Tick)?)null;
            owned.Value.MarkDirty();
            return owned.Value.BuildCurrentSnapshots(session, includeExplored: true);
        });
        if (snap.HasValue)
        {
            await Clients.Caller.SendAsync("MapTerrain", snap.Value.Map);
            await Clients.Caller.SendAsync("WorldTick", snap.Value.Tick);
        }
    }

    public Task StopAction(Guid instanceId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return Task.CompletedTask;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return Task.CompletedTask;

        owned.Value.EnqueueCommand(session => session.MoveTargetWorld = null);
        return Task.CompletedTask;
    }

    public async Task CastSkillOnTarget(Guid instanceId, int slotIndex, Guid? targetMonsterId, float? targetX, float? targetY, bool standStill = false)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        await _partyCombat.HandlePartyCastSkillAsync(owned.Value, slotIndex, targetX, targetY, standStill, targetMonsterId);
    }

    public async Task CastSkillWithOptions(Guid instanceId, int slotIndex, float? targetX, float? targetY, bool standStill)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        await _partyCombat.HandlePartyCastSkillAsync(owned.Value, slotIndex, targetX, targetY, standStill);
    }

    public Task UseFlask(Guid instanceId, string flaskName)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return Task.CompletedTask;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return Task.CompletedTask;

        owned.Value.EnqueueCommand(session => session.TryUseUtilityFlask(flaskName));
        return Task.CompletedTask;
    }

    public Task Respawn(Guid instanceId)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return Task.CompletedTask;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return Task.CompletedTask;

        owned.Value.EnqueueCommand(session => session.RespawnAtCheckpoint());
        return Task.CompletedTask;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.User != null && Context.User.TryGetUserId(out var userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroupName(userId));
            if (Context.Items.TryGetValue(InstanceKey, out var obj) && obj is Guid instanceId)
            {
                var owned = _instances.GetOwnedActor(userId, instanceId);
                if (owned.Success && owned.Value != null)
                {
                    _instances.UnregisterConnection(instanceId, Context.ConnectionId);
                    owned.Value.OnClientDisconnected();
                    if (owned.Value.ConnectedClients == 0)
                    {
                        _channels.LeaveChannel(owned.Value.CharacterId);
                        _instances.FieldZones.DetachCharacter(owned.Value.CharacterId);
                    }
                    if (owned.Value.IsDirty || owned.Value.ConnectedClients == 0)
                    {
                        try { await _instances.CheckpointSaveAsync(instanceId, "disconnect", forceImmediate: true); }
                        catch (Exception ex) { _logger.LogWarning(ex, "OnDisconnected checkpoint failed for instance {InstanceId}.", instanceId); }
                    }
                }
            }
        }
        await base.OnDisconnectedAsync(exception);
    }
}
