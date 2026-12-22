using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rpg.Api.Data;
using Rpg.Application.Contracts;
using Rpg.Core.Items;
using Rpg.Core.Save;

namespace Rpg.Api.Services;

public sealed record LeaderboardEntryDto(
    int Rank,
    Guid CharacterId,
    string CharacterName,
    string Archetype,
    int Level,
    int BossKillsCount,
    int HighestEndgameTier,
    string CurrentAreaId,
    string LastChannelId,
    double PlaytimeSeconds);

public sealed record StashItemDto(
    Guid Id,
    string BaseItemId,
    string? UniqueId,
    string DisplayName,
    string Slot,
    string Rarity,
    int ItemLevel,
    DateTimeOffset StoredAtUtc);

public sealed record MarketListingDto(
    Guid Id,
    Guid SellerUserId,
    string SellerCharacterName,
    string BaseItemId,
    string? UniqueId,
    string DisplayName,
    string Slot,
    string Rarity,
    int ItemLevel,
    string PriceOrbType,
    int PriceAmount,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? SoldAtUtc);

public sealed record PendingPayoutDto(
    Guid Id,
    string OrbType,
    int Amount,
    string SourceDescription,
    DateTimeOffset CreatedAtUtc);

public sealed record EconomyActionResult(
    bool Success,
    string Message,
    int StatusCode,
    InventoryAndBuildSnapshot? Build = null);

public sealed class SocialEconomyService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly IDbContextFactory<RpgDbContext> _dbFactory;
    private readonly GameInstanceManager _instances;

    public SocialEconomyService(IDbContextFactory<RpgDbContext> dbFactory, GameInstanceManager instances)
    {
        _dbFactory = dbFactory;
        _instances = instances;
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(
        string sort = "level",
        int limit = 25,
        CancellationToken ct = default)
    {
        int take = Math.Clamp(limit, 1, 100);
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var rows = await db.Characters
            .AsNoTracking()
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Archetype,
                c.Level,
                c.BossKillsCount,
                c.HighestEndgameTier,
                c.CurrentAreaId,
                c.LastChannelId,
                c.PlaytimeSeconds
            })
            .ToListAsync(ct);

        var sorted = (sort ?? "level").Trim().ToLowerInvariant() switch
        {
            "bosses" => rows.OrderByDescending(r => r.BossKillsCount).ThenByDescending(r => r.Level),
            "tier" => rows.OrderByDescending(r => r.HighestEndgameTier).ThenByDescending(r => r.Level),
            "playtime" => rows.OrderByDescending(r => r.PlaytimeSeconds).ThenByDescending(r => r.Level),
            _ => rows.OrderByDescending(r => r.Level).ThenByDescending(r => r.BossKillsCount)
        };

        return sorted
            .Take(take)
            .Select((r, idx) => new LeaderboardEntryDto(
                idx + 1, r.Id, r.Name, r.Archetype, r.Level, r.BossKillsCount,
                r.HighestEndgameTier, r.CurrentAreaId, r.LastChannelId, r.PlaytimeSeconds))
            .ToList();
    }

    public async Task<IReadOnlyList<StashItemDto>> ListStashAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var list = await db.AccountStashItems
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new StashItemDto(x.Id, x.BaseItemId, x.UniqueId, x.DisplayName, x.Slot, x.Rarity, x.ItemLevel, x.StoredAtUtc))
            .ToListAsync(ct);
        return list.OrderByDescending(x => x.StoredAtUtc).ToList();
    }

    public async Task<EconomyActionResult> DepositToStashAsync(
        Guid userId,
        Guid instanceId,
        Guid itemInstanceId,
        CancellationToken ct = default)
    {
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        var actor = owned.Value;
        var removed = await actor.ExecuteAsync<(ItemInstance? Item, SavedItemDto? Dto, InventoryAndBuildSnapshot? Build)>(s =>
        {
            var item = s.Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
                ?? s.Inventory.OverflowItems.FirstOrDefault(o => o.InstanceId == itemInstanceId);
            if (item == null) return (null, null, null);

            s.Inventory.RemoveItem(itemInstanceId);
            var dto = SaveManager.ToSavedItem(item);
            actor.MarkDirty();
            return (item, dto, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
        }, ct);

        if (removed.Item == null || removed.Dto == null)
            return new(false, "Item not found in satchel.", 404);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.AccountStashItems.Add(new AccountStashItemEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            BaseItemId = removed.Item.BaseItem.Id,
            UniqueId = removed.Item.UniqueId,
            DisplayName = removed.Item.DisplayName,
            Slot = removed.Item.BaseItem.Slot.ToString(),
            Rarity = removed.Item.Rarity.ToString(),
            ItemLevel = removed.Item.ItemLevel,
            SavedItemJson = JsonSerializer.Serialize(removed.Dto, JsonOptions),
            StoredAtUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await _instances.SaveInstanceAsync(instanceId, ct);

        return new(true, $"Deposited {removed.Item.DisplayName} to shared stash.", 200, removed.Build);
    }

    public async Task<EconomyActionResult> WithdrawFromStashAsync(
        Guid userId,
        Guid instanceId,
        Guid stashItemId,
        CancellationToken ct = default)
    {
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var row = await db.AccountStashItems.FirstOrDefaultAsync(x => x.Id == stashItemId, ct);
        if (row == null) return new(false, "Stash item not found.", 404);
        if (row.UserId != userId) return new(false, "You do not own this stash item.", 403);

        var dto = JsonSerializer.Deserialize<SavedItemDto>(row.SavedItemJson, JsonOptions);
        if (dto == null) return new(false, "Corrupt stash item payload.", 500);

        var actor = owned.Value;
        var res = await actor.ExecuteAsync(s =>
        {
            var warnings = new List<string>();
            var inst = SaveManager.FromSavedItem(
                dto, s.Catalog.BaseItems, s.Catalog.Affixes, s.Catalog.UniqueItems,
                s.Catalog.Components, s.Catalog.MonsterInfrequents, warnings);
            if (inst == null) return (Ok: false, Build: (InventoryAndBuildSnapshot?)null);

            s.Inventory.TryAddItem(inst);
            actor.MarkDirty();
            return (Ok: true, Build: GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
        }, ct);

        if (!res.Ok) return new(false, "Failed to reconstruct item from stash.", 400);

        db.AccountStashItems.Remove(row);
        await db.SaveChangesAsync(ct);
        await _instances.SaveInstanceAsync(instanceId, ct);

        return new(true, $"Withdrew {row.DisplayName} from shared stash.", 200, res.Build);
    }

    public async Task<IReadOnlyList<MarketListingDto>> BrowseMarketAsync(
        string? rarity,
        string? slot,
        string? query,
        string? status = "Active",
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        IQueryable<MarketListingEntity> q = db.MarketListings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(rarity) && !rarity.Equals("All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(x => x.Rarity == rarity);
        if (!string.IsNullOrWhiteSpace(slot) && !slot.Equals("All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(x => x.Slot == slot);

        var rows = await q
            .Select(x => new MarketListingDto(
                x.Id, x.SellerUserId, x.SellerCharacterName, x.BaseItemId, x.UniqueId,
                x.DisplayName, x.Slot, x.Rarity, x.ItemLevel, x.PriceOrbType, x.PriceAmount,
                x.Status, x.CreatedAtUtc, x.SoldAtUtc))
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(query))
        {
            string term = query.Trim();
            rows = rows.Where(r =>
                r.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.SellerCharacterName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return rows.OrderByDescending(r => r.CreatedAtUtc).Take(100).ToList();
    }

    public async Task<EconomyActionResult> ListOnMarketAsync(
        Guid userId,
        Guid instanceId,
        Guid itemInstanceId,
        string orbType,
        int priceAmount,
        CancellationToken ct = default)
    {
        if (priceAmount <= 0 || priceAmount > 9999)
            return new(false, "Price must be between 1 and 9999 orbs.", 400);
        if (!Enum.TryParse<CurrencyOrbType>(orbType, ignoreCase: true, out var orb))
            return new(false, $"Invalid currency orb '{orbType}'.", 400);

        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        var actor = owned.Value;
        var removed = await actor.ExecuteAsync<(ItemInstance? Item, SavedItemDto? Dto, string Seller, InventoryAndBuildSnapshot? Build)>(s =>
        {
            var item = s.Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
                ?? s.Inventory.OverflowItems.FirstOrDefault(o => o.InstanceId == itemInstanceId);
            if (item == null) return (null, null, string.Empty, null);

            s.Inventory.RemoveItem(itemInstanceId);
            var dto = SaveManager.ToSavedItem(item);
            actor.MarkDirty();
            return (item, dto, s.Player.Name, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
        }, ct);

        if (removed.Item == null || removed.Dto == null)
            return new(false, "Item not found in satchel.", 404);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.MarketListings.Add(new MarketListingEntity
        {
            Id = Guid.NewGuid(),
            SellerUserId = userId,
            SellerCharacterName = removed.Seller,
            BaseItemId = removed.Item.BaseItem.Id,
            UniqueId = removed.Item.UniqueId,
            DisplayName = removed.Item.DisplayName,
            Slot = removed.Item.BaseItem.Slot.ToString(),
            Rarity = removed.Item.Rarity.ToString(),
            ItemLevel = removed.Item.ItemLevel,
            SavedItemJson = JsonSerializer.Serialize(removed.Dto, JsonOptions),
            PriceOrbType = orb.ToString(),
            PriceAmount = priceAmount,
            Status = "Active",
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await _instances.SaveInstanceAsync(instanceId, ct);

        return new(true, $"Listed {removed.Item.DisplayName} for {priceAmount} {orb}.", 201, removed.Build);
    }

    public async Task<EconomyActionResult> BuyMarketListingAsync(
        Guid userId,
        Guid instanceId,
        Guid listingId,
        CancellationToken ct = default)
    {
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var listing = await db.MarketListings.FirstOrDefaultAsync(x => x.Id == listingId, ct);
        if (listing == null) return new(false, "Listing not found.", 404);
        if (listing.Status != "Active") return new(false, "Listing is no longer active.", 409);
        if (listing.SellerUserId == userId) return new(false, "You cannot buy your own listing.", 400);
        if (!Enum.TryParse<CurrencyOrbType>(listing.PriceOrbType, ignoreCase: true, out var orb))
            return new(false, "Listing currency is invalid.", 500);

        var dto = JsonSerializer.Deserialize<SavedItemDto>(listing.SavedItemJson, JsonOptions);
        if (dto == null) return new(false, "Corrupt listing item data.", 500);

        var actor = owned.Value;
        var purchase = await actor.ExecuteAsync(s =>
        {
            int balance = s.CurrencyStash.GetValueOrDefault(orb, 0);
            if (balance < listing.PriceAmount)
                return (Ok: false, Msg: $"Need {listing.PriceAmount} {orb} (have {balance}).", Build: (InventoryAndBuildSnapshot?)null);

            var warnings = new List<string>();
            var inst = SaveManager.FromSavedItem(
                dto, s.Catalog.BaseItems, s.Catalog.Affixes, s.Catalog.UniqueItems,
                s.Catalog.Components, s.Catalog.MonsterInfrequents, warnings);
            if (inst == null) return (Ok: false, Msg: "Failed to construct purchased item.", Build: (InventoryAndBuildSnapshot?)null);

            s.CurrencyStash[orb] = balance - listing.PriceAmount;
            s.Inventory.TryAddItem(inst);
            actor.MarkDirty();
            return (Ok: true, Msg: $"Purchased {listing.DisplayName} for {listing.PriceAmount} {orb}.", Build: GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId));
        }, ct);

        if (!purchase.Ok) return new(false, purchase.Msg, 400);

        listing.Status = "Sold";
        listing.BuyerUserId = userId;
        listing.SoldAtUtc = DateTimeOffset.UtcNow;

        db.PendingCurrencyPayouts.Add(new PendingCurrencyPayoutEntity
        {
            Id = Guid.NewGuid(),
            UserId = listing.SellerUserId,
            OrbType = orb.ToString(),
            Amount = listing.PriceAmount,
            SourceDescription = $"Sold {listing.DisplayName}",
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(ct);
        await _instances.SaveInstanceAsync(instanceId, ct);

        return new(true, purchase.Msg, 200, purchase.Build);
    }

    public async Task<EconomyActionResult> CancelMarketListingAsync(
        Guid userId,
        Guid instanceId,
        Guid listingId,
        CancellationToken ct = default)
    {
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var listing = await db.MarketListings.FirstOrDefaultAsync(x => x.Id == listingId, ct);
        if (listing == null) return new(false, "Listing not found.", 404);
        if (listing.SellerUserId != userId) return new(false, "You do not own this listing.", 403);
        if (listing.Status != "Active") return new(false, "Listing is no longer active.", 409);

        var dto = JsonSerializer.Deserialize<SavedItemDto>(listing.SavedItemJson, JsonOptions);
        if (dto == null) return new(false, "Corrupt listing payload.", 500);

        var actor = owned.Value;
        var res = await actor.ExecuteAsync(s =>
        {
            var warnings = new List<string>();
            var inst = SaveManager.FromSavedItem(
                dto, s.Catalog.BaseItems, s.Catalog.Affixes, s.Catalog.UniqueItems,
                s.Catalog.Components, s.Catalog.MonsterInfrequents, warnings);
            if (inst != null) s.Inventory.TryAddItem(inst);
            actor.MarkDirty();
            return GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId);
        }, ct);

        listing.Status = "Cancelled";
        await db.SaveChangesAsync(ct);
        await _instances.SaveInstanceAsync(instanceId, ct);

        return new(true, $"Cancelled listing for {listing.DisplayName}.", 200, res);
    }

    public async Task<IReadOnlyList<PendingPayoutDto>> ListPendingPayoutsAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var list = await db.PendingCurrencyPayouts
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.ClaimedAtUtc == null)
            .Select(x => new PendingPayoutDto(x.Id, x.OrbType, x.Amount, x.SourceDescription, x.CreatedAtUtc))
            .ToListAsync(ct);
        return list.OrderByDescending(x => x.CreatedAtUtc).ToList();
    }

    public async Task<EconomyActionResult> ClaimPayoutsAsync(
        Guid userId,
        Guid instanceId,
        CancellationToken ct = default)
    {
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var pending = await db.PendingCurrencyPayouts
            .Where(x => x.UserId == userId && x.ClaimedAtUtc == null)
            .ToListAsync(ct);

        if (pending.Count == 0)
            return new(true, "No pending sales payouts.", 200);

        var actor = owned.Value;
        var build = await actor.ExecuteAsync(s =>
        {
            foreach (var p in pending)
            {
                if (Enum.TryParse<CurrencyOrbType>(p.OrbType, ignoreCase: true, out var orb))
                {
                    s.CurrencyStash[orb] = s.CurrencyStash.GetValueOrDefault(orb, 0) + p.Amount;
                }
            }
            actor.MarkDirty();
            return GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId);
        }, ct);

        var now = DateTimeOffset.UtcNow;
        foreach (var p in pending) p.ClaimedAtUtc = now;
        await db.SaveChangesAsync(ct);
        await _instances.SaveInstanceAsync(instanceId, ct);

        return new(true, $"Claimed {pending.Count} market payout(s).", 200, build);
    }
}
