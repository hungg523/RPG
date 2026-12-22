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

    public GameHub(
        GameInstanceManager instances,
        ChannelDirectory channels,
        PartyCombatCoordinator partyCombat)
    {
        _instances = instances;
        _channels = channels;
        _partyCombat = partyCombat;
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

        if (Context.Items.TryGetValue(InstanceKey, out var prevObj) && prevObj is Guid prevId && prevId != instanceId)
        {
            await LeaveInstance(prevId);
        }

        var actor = owned.Value;
        Context.Items[InstanceKey] = instanceId;
        Context.Items[ChannelKey] = actor.ChannelId;
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(instanceId));
        await Groups.AddToGroupAsync(Context.ConnectionId, ChannelGroupName(actor.ChannelId));
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroupName(userId));
        actor.OnClientConnected();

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

        var recorded = _channels.RecordChat(
            actor.ChannelId, scope, sender.AreaId, actor.CharacterId, sender.Name, sender.Archetype, message);
        if (recorded == null) return;

        await Clients.Group(ChannelGroupName(actor.ChannelId)).SendAsync("ChatMessage", recorded);
    }

    public async Task LeaveInstance(Guid instanceId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(instanceId));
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
                }
                if (owned.Value.IsDirty || owned.Value.ConnectedClients == 0)
                    try { await _instances.CheckpointSaveAsync(instanceId, "disconnect", forceImmediate: true); } catch { }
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

    public async Task CastSkill(Guid instanceId, int slotIndex, float? targetX, float? targetY)
    {
        if (Context.User == null || !Context.User.TryGetUserId(out var userId)) return;
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null) return;

        await _partyCombat.HandlePartyCastSkillAsync(owned.Value, slotIndex, targetX, targetY);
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
                    owned.Value.OnClientDisconnected();
                    if (owned.Value.ConnectedClients == 0)
                    {
                        _channels.LeaveChannel(owned.Value.CharacterId);
                    }
                    if (owned.Value.IsDirty || owned.Value.ConnectedClients == 0)
                        try { await _instances.CheckpointSaveAsync(instanceId, "disconnect", forceImmediate: true); } catch { }
                }
            }
        }
        await base.OnDisconnectedAsync(exception);
    }
}
