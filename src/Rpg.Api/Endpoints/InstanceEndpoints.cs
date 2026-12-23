using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Rpg.Api.Auth;
using Rpg.Api.Services;
using Rpg.Application.Channels;
using Rpg.Application.Contracts;
using Rpg.Application.Session;
using Rpg.Core.Items;

namespace Rpg.Api.Endpoints;

public sealed record EnterInstanceRequest(Guid CharacterId, string? ChannelId = null);
public sealed record SwitchChannelRequest(string ChannelId);
public sealed record EquipItemRequest(Guid ItemInstanceId);
public sealed record UnequipSlotRequest(string Slot);
public sealed record CraftOrbRequest(Guid ItemInstanceId, string OrbType);
public sealed record AttachComponentRequest(Guid ItemInstanceId, string ComponentId);
public sealed record SalvageItemRequest(Guid ItemInstanceId);
public sealed record CrucibleExperimentRequest(IReadOnlyList<string> InputMaterials);
public sealed record CrucibleCraftRequest(string BlueprintId);
public sealed record SpireEnterRequest(bool AdvanceNext = false, ulong? RunSeed = null);
public sealed record CrucibleActionResponse(bool Success, string Message, string Outcome, string? BlueprintId, string? ProducedId, int MatchedMaterials, InventoryAndBuildSnapshot Build);
public sealed record TownPortalRequest(bool ReturnToPrevious = false);
public sealed record AllocateAttributeRequest(string Attribute, int Points = 1);
public sealed record AllocateNodeRequest(string NodeId);
public sealed record AssignSkillSlotRequest(int SlotIndex, string SkillId, IReadOnlyList<string> SupportIds);
public sealed record WaypointRequest(string AreaId, int Tier = 1);
public sealed record TurnInQuestRequest(string? NpcId = null);
public sealed record NewMapInstanceRequest(string? AreaId = null, int? Tier = null);

public sealed record ActionBuildResponse(bool Success, string Message, InventoryAndBuildSnapshot Build);
public sealed record TalkNpcResponse(bool Success, string Message, InventoryAndBuildSnapshot Build, IReadOnlyList<Rpg.Core.World.NpcDialogueLine> Lines);
public sealed record ActionWorldResponse(bool Success, string Message, MapTerrainSnapshot MapTerrain, WorldTickSnapshot WorldTick, InventoryAndBuildSnapshot Build);

public static class InstanceEndpoints
{
    public static RouteGroupBuilder MapInstanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/instances")
            .WithTags("Instances")
            .RequireAuthorization()
            .RequireRateLimiting("api");

        group.MapPost("/enter", async (
            ClaimsPrincipal user,
            [FromBody] EnterInstanceRequest req,
            GameInstanceManager manager,
            CancellationToken ct) =>
        {
            var res = await manager.EnterWorldAsync(user.GetRequiredUserId(), req.CharacterId, req.ChannelId, ct);
            return res.Success
                ? Results.Ok(res.Value)
                : Results.Problem(title: "Cannot enter world", detail: res.ErrorMessage, statusCode: res.StatusCode);
        })
        .Produces<EnterWorldResponse>(200);

        group.MapPost("/{instanceId:guid}/channel/switch", async (
            Guid instanceId,
            ClaimsPrincipal user,
            [FromBody] SwitchChannelRequest req,
            GameInstanceManager manager,
            CancellationToken ct) =>
        {
            var res = await manager.SwitchChannelAsync(user.GetRequiredUserId(), instanceId, req.ChannelId, ct);
            return res.Success
                ? Results.Ok(res.Value)
                : Results.Problem(title: "Channel switch failed", detail: res.ErrorMessage, statusCode: res.StatusCode);
        })
        .Produces<SwitchChannelResponse>(200)
        .ProducesProblem(404)
        .ProducesProblem(409);

        group.MapGet("/{instanceId:guid}/chat", async (
            Guid instanceId,
            ClaimsPrincipal user,
            GameInstanceManager manager,
            ChannelDirectory channels,
            CancellationToken ct) =>
        {
            var owned = manager.GetOwnedActor(user.GetRequiredUserId(), instanceId);
            if (!owned.Success || owned.Value == null)
                return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

            var actor = owned.Value;
            string areaId = await actor.ExecuteAsync(s => s.WorldMap.CurrentArea?.Id ?? "AR01", ct);
            return Results.Ok(channels.GetRecentChat(actor.ChannelId, areaId));
        })
        .Produces<IReadOnlyList<ChannelChatMessageDto>>(200);

        group.MapGet("/{instanceId:guid}/state", async (
            Guid instanceId,
            ClaimsPrincipal user,
            GameInstanceManager manager,
            ChannelDirectory channels,
            CancellationToken ct) =>
        {
            var owned = manager.GetOwnedActor(user.GetRequiredUserId(), instanceId);
            if (!owned.Success || owned.Value == null)
                return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

            var actor = owned.Value;
            var snap = await actor.ExecuteAsync(s =>
            {
                var pair = actor.BuildCurrentSnapshots(s, includeExplored: true);
                var build = GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId);
                return (pair.Map, pair.Tick, build, areaId: s.WorldMap.CurrentArea?.Id ?? "AR01");
            }, ct);
            var ch = channels.GetChannelSummary(actor.ChannelId)
                ?? channels.GetChannelSummary(channels.GetDefaultChannelId())!;
            var chat = channels.GetRecentChat(actor.ChannelId, snap.areaId);
            return Results.Ok(new EnterWorldResponse(actor.InstanceId, snap.Map, snap.Tick, snap.build, ch, chat));
        });

        group.MapPost("/{instanceId:guid}/save", async (
            Guid instanceId,
            ClaimsPrincipal user,
            GameInstanceManager manager,
            CancellationToken ct) =>
        {
            var owned = manager.GetOwnedActor(user.GetRequiredUserId(), instanceId);
            if (!owned.Success)
                return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

            bool ok = await manager.SaveInstanceAsync(instanceId, ct);
            return ok ? Results.Ok(new { saved = true }) : Results.Problem(title: "Save failed", statusCode: 500);
        });

        group.MapPost("/{instanceId:guid}/inventory/equip", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] EquipItemRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.EquipFromInventory(req.ItemInstanceId);
                return (r.Success, r.Reason);
            }, ct));

        group.MapPost("/{instanceId:guid}/inventory/unequip", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] UnequipSlotRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                if (!Enum.TryParse<ItemSlot>(req.Slot, ignoreCase: true, out var slot))
                    return (false, $"Invalid slot '{req.Slot}'.");
                bool ok = s.UnequipToInventory(slot);
                return (ok, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/inventory/auto-equip", (
            Guid instanceId, ClaimsPrincipal user, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                s.AutoEquipBest();
                return (true, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/inventory/craft-orb", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] CraftOrbRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                if (!CurrencyAliasResolver.TryResolveLegacyOrb(req.OrbType, out var orb))
                    return (false, $"Invalid currency '{req.OrbType}'.");
                var r = s.CraftItemWithOrb(req.ItemInstanceId, orb);
                return (r.Success, r.Message);
            }, ct));

        group.MapPost("/{instanceId:guid}/inventory/attach-component", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] AttachComponentRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.AttachComponentToItem(req.ItemInstanceId, req.ComponentId);
                return (r.Success, r.Message);
            }, ct));

        group.MapPost("/{instanceId:guid}/inventory/salvage", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] SalvageItemRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.SalvageInventoryItem(req.ItemInstanceId);
                return r != null ? (true, r.Summary) : (false, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/crafting/crucible/experiment", async (
            Guid instanceId, ClaimsPrincipal user, [FromBody] CrucibleExperimentRequest req, GameInstanceManager m, CancellationToken ct) =>
        {
            var owned = m.GetOwnedActor(user.GetRequiredUserId(), instanceId);
            if (!owned.Success || owned.Value == null)
                return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

            if (req.InputMaterials == null || req.InputMaterials.Count == 0 || req.InputMaterials.Count > 4)
                return Results.Problem(title: "Invalid experiment", detail: "Provide 1 to 4 material IDs.", statusCode: 400);

            var actor = owned.Value;
            var response = await actor.ExecuteAsync(s =>
            {
                var r = s.ExperimentInCrucible(req.InputMaterials);
                bool ok = !string.IsNullOrEmpty(r.ProducedMaterialOrComponentId) || r.Outcome == CrucibleOutcomeKind.PartialClue;
                if (ok) actor.MarkDirty();
                return new CrucibleActionResponse(ok, s.LastStatusToast, r.Outcome.ToString(), r.BlueprintId, r.ProducedMaterialOrComponentId, r.MatchedMaterials, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
            }, ct);

            if (response.Success)
            {
                await m.CheckpointSaveAsync(instanceId, "build_action", forceImmediate: true, ct);
                return Results.Ok(response);
            }
            return Results.Problem(title: "Experiment rejected", detail: response.Message, statusCode: 400);
        })
        .Produces<CrucibleActionResponse>(200);

        group.MapPost("/{instanceId:guid}/crafting/crucible/craft", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] CrucibleCraftRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.CraftKnownBlueprint(req.BlueprintId);
                return (r.Success, r.Message);
            }, ct));

        group.MapPost("/{instanceId:guid}/spire/enter", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] SpireEnterRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunWorldAction(instanceId, user, m, s =>
            {
                s.EnterEndlessSpireFloor(req.AdvanceNext, req.RunSeed);
                return (true, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/spire/abandon", (
            Guid instanceId, ClaimsPrincipal user, GameInstanceManager m, CancellationToken ct) =>
            RunWorldAction(instanceId, user, m, s =>
            {
                s.AbandonSpireAndReturnToHub();
                return (true, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/progression/allocate-attribute", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] AllocateAttributeRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                bool ok = s.AllocateAttribute(req.Attribute, Math.Max(1, req.Points));
                return (ok, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/progression/allocate-passive", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] AllocateNodeRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.AllocatePassive(req.NodeId);
                return (r.Success, r.Message);
            }, ct));

        group.MapPost("/{instanceId:guid}/progression/allocate-fishbone", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] AllocateNodeRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.AllocateFishboneNode(req.NodeId);
                return (r.Success, r.Message);
            }, ct));

        group.MapPost("/{instanceId:guid}/progression/refund-fishbone", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] AllocateNodeRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                var r = s.RefundFishboneNode(req.NodeId);
                return (r.Success, r.Message);
            }, ct));

        group.MapPost("/{instanceId:guid}/skills/slot", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] AssignSkillSlotRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s =>
            {
                bool ok = s.AssignSkillBarSlot(req.SlotIndex, req.SkillId, req.SupportIds);
                return (ok, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/world/waypoint", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] WaypointRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunWorldAction(instanceId, user, m, s =>
            {
                bool ok = s.TravelToWaypoint(req.AreaId, req.Tier);
                return (ok, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/world/new-instance", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] NewMapInstanceRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunWorldAction(instanceId, user, m, s =>
            {
                bool ok = s.OpenNewMapInstance(req.AreaId, req.Tier);
                return (ok, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/world/respawn", (
            Guid instanceId, ClaimsPrincipal user, GameInstanceManager m, CancellationToken ct) =>
            RunWorldAction(instanceId, user, m, s =>
            {
                s.RespawnAtCheckpoint();
                return (true, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/world/town-portal", (
            Guid instanceId, ClaimsPrincipal user, [FromBody] TownPortalRequest req, GameInstanceManager m, CancellationToken ct) =>
            RunWorldAction(instanceId, user, m, s =>
            {
                bool ok = req.ReturnToPrevious ? s.TryReturnFromHubPortal() : s.TryReturnToHub();
                return (ok, s.LastStatusToast);
            }, ct));

        group.MapPost("/{instanceId:guid}/npcs/{npcId}/talk", async (
            Guid instanceId, string npcId, ClaimsPrincipal user, GameInstanceManager m, CancellationToken ct) =>
        {
            var owned = m.GetOwnedActor(user.GetRequiredUserId(), instanceId);
            if (!owned.Success || owned.Value == null)
                return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

            var actor = owned.Value;
            var result = await actor.ExecuteAsync(s =>
            {
                var r = s.TalkToNpc(npcId);
                if (r.Success) actor.MarkDirty();
                return new TalkNpcResponse(r.Success, r.Message, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), r.Lines);
            }, ct);

            if (result.Success)
            {
                await m.CheckpointSaveAsync(instanceId, "build_action", forceImmediate: true, ct);
                return Results.Ok(result);
            }
            return Results.Problem(title: "Action rejected", detail: result.Message, statusCode: 400);
        });

        group.MapPost("/{instanceId:guid}/quests/{questId}/accept", (
            Guid instanceId, string questId, ClaimsPrincipal user, GameInstanceManager m, CancellationToken ct) =>
            RunBuildAction(instanceId, user, m, s => s.AcceptQuest(questId), ct));

        group.MapPost("/{instanceId:guid}/quests/{questId}/turn-in", async (
            Guid instanceId, string questId, HttpContext http, ClaimsPrincipal user, GameInstanceManager m, CancellationToken ct) =>
        {
            string? reqNpcId = http.Request.Query.TryGetValue("npcId", out var qNpc) ? qNpc.ToString() : null;
            if (string.IsNullOrWhiteSpace(reqNpcId) && http.Request.ContentLength > 0 &&
                (http.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) ?? false))
            {
                var body = await http.Request.ReadFromJsonAsync<TurnInQuestRequest>(cancellationToken: ct);
                reqNpcId = body?.NpcId;
            }
            return await RunBuildAction(instanceId, user, m, s =>
            {
                string? effectiveNpcId = !string.IsNullOrWhiteSpace(reqNpcId) ? reqNpcId.Trim() : s.LastTalkedNpcId;
                return s.TurnInQuest(questId, effectiveNpcId);
            }, ct);
        });

        return group;
    }

    private static async Task<IResult> RunBuildAction(
        Guid instanceId,
        ClaimsPrincipal user,
        GameInstanceManager manager,
        Func<GameSessionController, (bool Ok, string Msg)> action,
        CancellationToken ct)
    {
        var owned = manager.GetOwnedActor(user.GetRequiredUserId(), instanceId);
        if (!owned.Success || owned.Value == null)
            return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

        var actor = owned.Value;
        var result = await actor.ExecuteAsync(s =>
        {
            var (ok, msg) = action(s);
            if (ok) actor.MarkDirty();
            return new ActionBuildResponse(ok, msg, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
        }, ct);

        if (result.Success)
        {
            await manager.CheckpointSaveAsync(instanceId, "build_action", forceImmediate: true, ct);
            return Results.Ok(result);
        }
        return Results.Problem(title: "Action rejected", detail: result.Message, statusCode: 400);
    }

    private static async Task<IResult> RunWorldAction(
        Guid instanceId,
        ClaimsPrincipal user,
        GameInstanceManager manager,
        Func<GameSessionController, (bool Ok, string Msg)> action,
        CancellationToken ct)
    {
        var owned = manager.GetOwnedActor(user.GetRequiredUserId(), instanceId);
        if (!owned.Success || owned.Value == null)
            return Results.Problem(title: "Instance error", detail: owned.ErrorMessage, statusCode: owned.StatusCode);

        var actor = owned.Value;
        var result = await actor.ExecuteAsync(s =>
        {
            var (ok, msg) = action(s);
            if (ok) actor.MarkDirty();
            var pair = actor.BuildCurrentSnapshots(s, includeExplored: true);
            return new ActionWorldResponse(
                ok,
                msg,
                pair.Map,
                pair.Tick,
                GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
        }, ct);

        if (result.Success)
        {
            await manager.CheckpointSaveAsync(instanceId, "world_action", forceImmediate: true, ct);
            return Results.Ok(result);
        }
        return Results.Problem(title: "World action rejected", detail: result.Message, statusCode: 400);
    }
}
