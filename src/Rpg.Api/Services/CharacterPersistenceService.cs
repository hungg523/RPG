using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rpg.Api.Data;
using Rpg.Application.Session;
using Rpg.Core.Save;

namespace Rpg.Api.Services;

public sealed record CharacterSummaryDto(
    Guid Id,
    string Name,
    string Archetype,
    int Level,
    string CurrentAreaId,
    string LastChannelId,
    double PlaytimeSeconds,
    DateTimeOffset UpdatedAtUtc);

public sealed record CreateCharacterRequest(string Name, string Archetype, bool SandboxLevel24 = false);

public sealed record LoadedCharacterRecord(
    Guid Id,
    Guid UserId,
    string Name,
    string Archetype,
    string LastChannelId,
    SaveModel SaveModel);

public sealed record ServiceResult<T>(bool Success, T? Value, int StatusCode, string ErrorMessage = "");

public sealed class CharacterPersistenceService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly IDbContextFactory<RpgDbContext> _dbFactory;

    public CharacterPersistenceService(IDbContextFactory<RpgDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<CharacterSummaryDto>> ListCharactersAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var list = await db.Characters
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new CharacterSummaryDto(
                c.Id, c.Name, c.Archetype, c.Level, c.CurrentAreaId, c.LastChannelId, c.PlaytimeSeconds, c.UpdatedAtUtc))
            .ToListAsync(ct);
        return list.OrderByDescending(c => c.UpdatedAtUtc).ToList();
    }

    public async Task<ServiceResult<CharacterSummaryDto>> CreateCharacterAsync(
        Guid userId,
        CreateCharacterRequest req,
        CancellationToken ct = default)
    {
        string name = (req.Name ?? string.Empty).Trim();
        if (name.Length < 2 || name.Length > 24)
            return new(false, null, 400, "Character name must be between 2 and 24 characters.");

        string archetype = (req.Archetype ?? "ASSASSIN").Trim().ToUpperInvariant() switch
        {
            "ARCANIST" => "ARCANIST",
            "VANGUARD" => "VANGUARD",
            "ASSASSIN" => "ASSASSIN",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(archetype))
            return new(false, null, 400, "Archetype must be ASSASSIN, VANGUARD, or ARCANIST.");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        string normalizedName = name.ToUpperInvariant();
        if (await db.Characters.AnyAsync(c => c.UserId == userId && c.NormalizedName == normalizedName, ct))
            return new(false, null, 409, $"You already have a character named '{name}'.");

        ulong seed = (ulong)Random.Shared.NextInt64(1, long.MaxValue);
        var tempSession = new GameSessionController(seed, initializeStarterLoadout: false);
        tempSession.StartNewCampaignCharacter(name, archetype, trueLevel1Starter: !req.SandboxLevel24);
        var saveModel = tempSession.CaptureSaveModel();
        string json = JsonSerializer.Serialize(saveModel, JsonOptions);

        var now = DateTimeOffset.UtcNow;
        var entity = new CharacterEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            NormalizedName = normalizedName,
            Archetype = archetype,
            Level = saveModel.Level,
            CurrentAreaId = saveModel.CurrentAreaId,
            LastChannelId = "ch-01",
            BossKillsCount = saveModel.KilledBossIds.Count,
            HighestEndgameTier = Math.Max(1, saveModel.HighestEndgameTierUnlocked),
            SavePayloadJson = json,
            RowVersion = 1,
            PlaytimeSeconds = saveModel.PlaytimeSeconds,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Characters.Add(entity);
        await db.SaveChangesAsync(ct);

        var dto = new CharacterSummaryDto(
            entity.Id, entity.Name, entity.Archetype, entity.Level, entity.CurrentAreaId, entity.LastChannelId, entity.PlaytimeSeconds, entity.UpdatedAtUtc);
        return new(true, dto, 201);
    }

    public async Task<ServiceResult<bool>> DeleteCharacterAsync(Guid userId, Guid characterId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, ct);
        if (entity == null) return new(false, false, 404, "Character not found.");
        if (entity.UserId != userId) return new(false, false, 403, "You do not own this character.");

        db.Characters.Remove(entity);
        await db.SaveChangesAsync(ct);
        return new(true, true, 200);
    }

    public async Task<ServiceResult<LoadedCharacterRecord>> LoadCharacterAsync(Guid userId, Guid characterId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Characters.AsNoTracking().FirstOrDefaultAsync(c => c.Id == characterId, ct);
        if (entity == null) return new(false, null, 404, "Character not found.");
        if (entity.UserId != userId) return new(false, null, 403, "You do not own this character.");

        var model = JsonSerializer.Deserialize<SaveModel>(entity.SavePayloadJson, JsonOptions);
        if (model == null) return new(false, null, 500, "Failed to deserialize character save payload.");

        return new(true, new LoadedCharacterRecord(entity.Id, entity.UserId, entity.Name, entity.Archetype, entity.LastChannelId, model), 200);
    }

    public async Task<bool> SaveCharacterStateAsync(
        Guid characterId,
        SaveModel saveModel,
        string archetype,
        string? lastChannelId = null,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, ct);
        if (entity == null) return false;

        entity.Level = saveModel.Level;
        entity.Archetype = archetype;
        entity.CurrentAreaId = saveModel.CurrentAreaId;
        if (!string.IsNullOrWhiteSpace(lastChannelId))
            entity.LastChannelId = lastChannelId.Trim().ToLowerInvariant();
        entity.BossKillsCount = saveModel.KilledBossIds.Count;
        entity.HighestEndgameTier = Math.Max(1, saveModel.HighestEndgameTierUnlocked);
        entity.PlaytimeSeconds = saveModel.PlaytimeSeconds;
        entity.SavePayloadJson = JsonSerializer.Serialize(saveModel, JsonOptions);
        entity.RowVersion += 1;
        entity.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return true;
    }
}
