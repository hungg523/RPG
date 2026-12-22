using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rpg.Api.Data;
using Rpg.Application.Runtime;
using Rpg.Core.Items;
using Rpg.Core.Save;

namespace Rpg.Api.Services.Economy;

internal static class EconomyPersistenceHelper
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public static EconomyAuditLogEntity NewAuditLog(
        string actionType,
        Guid actorUserId,
        string itemDisplayName,
        Guid? characterId = null,
        Guid? itemInstanceId = null,
        Guid? counterpartyUserId = null,
        string? orbType = null,
        int orbDelta = 0,
        Guid? referenceId = null)
        => new()
        {
            Id = Guid.NewGuid(),
            ActionType = actionType,
            ActorUserId = actorUserId,
            CounterpartyUserId = counterpartyUserId,
            CharacterId = characterId,
            ItemInstanceId = itemInstanceId,
            ItemDisplayName = itemDisplayName,
            OrbType = orbType,
            OrbDelta = orbDelta,
            ReferenceId = referenceId,
            CreatedAtUtc = DateTime.UtcNow
        };

    public static async Task<int> PersistActorCharacterInTransactionAsync(
        RpgDbContext db,
        GameInstanceActor actor,
        CancellationToken ct)
    {
        var payload = await actor.ExecuteAsync(
            s => (Model: s.CaptureSaveModel(), Archetype: s.ActiveBuildArchetype), ct);

        var entity = await db.Characters.FirstOrDefaultAsync(c => c.Id == actor.CharacterId, ct);
        if (entity == null) return 0;

        SaveModel model = payload.Model;
        entity.Level = model.Level;
        entity.Archetype = payload.Archetype;
        entity.CurrentAreaId = model.CurrentAreaId;
        string channel = actor.ChannelId;
        if (!string.IsNullOrWhiteSpace(channel))
            entity.LastChannelId = channel.Trim().ToLowerInvariant();
        entity.BossKillsCount = model.KilledBossIds.Count;
        entity.HighestEndgameTier = Math.Max(1, model.HighestEndgameTierUnlocked);
        entity.PlaytimeSeconds = model.PlaytimeSeconds;
        entity.SavePayloadJson = JsonSerializer.Serialize(model, JsonOptions);
        entity.RowVersion += 1;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        return entity.RowVersion;
    }

    public static Task RestoreActorItemAsync(GameInstanceActor actor, ItemInstance item)
        => actor.ExecuteAsync(s =>
        {
            s.Inventory.TryAddItem(item);
            actor.MarkDirty();
            return true;
        }, CancellationToken.None);

    public static Task RemoveActorItemAsync(GameInstanceActor actor, Guid itemInstanceId)
        => actor.ExecuteAsync(s =>
        {
            s.Inventory.RemoveItem(itemInstanceId);
            actor.MarkDirty();
            return true;
        }, CancellationToken.None);
}
