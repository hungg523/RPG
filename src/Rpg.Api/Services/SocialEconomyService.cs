using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rpg.Api.Data;
using Rpg.Application.Contracts;
using Rpg.Application.Runtime;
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

public sealed record EconomyCurrencyBreakdownDto(
    string CanonicalId,
    string DisplayName,
    int ListingCount,
    long VolumeUnits,
    long BurnedUnits,
    long VolumeFlameDust,
    long BurnedFlameDust);

public sealed record EconomySummaryDto(
    int ActiveListings,
    int SoldListings,
    int PendingPayouts,
    int BurnFeePercent,
    long TotalVolumeFlameDust,
    long TotalBurnedFlameDust,
    string TotalVolumeFormatted,
    string TotalBurnedFormatted,
    IReadOnlyList<EconomyCurrencyBreakdownDto> ByCurrency);

public sealed class SocialEconomyService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly IDbContextFactory<RpgDbContext> _dbFactory;
    private readonly GameInstanceManager _instances;
    private readonly CharacterWriteCoordinator _writeCoordinator;

    public SocialEconomyService(
        IDbContextFactory<RpgDbContext> dbFactory,
        GameInstanceManager instances,
        CharacterWriteCoordinator? writeCoordinator = null)
    {
        _dbFactory = dbFactory;
        _instances = instances;
        _writeCoordinator = writeCoordinator ?? new CharacterWriteCoordinator();
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(
        string sort = "level",
        int limit = 25,
        CancellationToken ct = default)
    {
        int take = Math.Clamp(limit, 1, 100);
        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        IQueryable<CharacterEntity> ranked = (sort ?? "level").Trim().ToLowerInvariant() switch
        {
            "bosses" => db.Characters.OrderByDescending(c => c.BossKillsCount).ThenByDescending(c => c.Level),
            "tier" => db.Characters.OrderByDescending(c => c.HighestEndgameTier).ThenByDescending(c => c.Level),
            "playtime" => db.Characters.OrderByDescending(c => c.PlaytimeSeconds).ThenByDescending(c => c.Level),
            _ => db.Characters.OrderByDescending(c => c.Level).ThenByDescending(c => c.BossKillsCount)
        };

        var rows = await ranked
            .Take(take)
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

        return rows
            .Select((r, idx) => new LeaderboardEntryDto(
                idx + 1, r.Id, r.Name, r.Archetype, r.Level, r.BossKillsCount,
                r.HighestEndgameTier, r.CurrentAreaId, r.LastChannelId, r.PlaytimeSeconds))
            .ToList();
    }

    public async Task<IReadOnlyList<StashItemDto>> ListStashAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var rows = await db.AccountStashItems
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.StoredAtUtc)
            .Select(x => new { x.Id, x.BaseItemId, x.UniqueId, x.DisplayName, x.Slot, x.Rarity, x.ItemLevel, x.StoredAtUtc })
            .ToListAsync(ct);
        return rows.Select(x => new StashItemDto(
            x.Id, x.BaseItemId, x.UniqueId, x.DisplayName, x.Slot, x.Rarity, x.ItemLevel, UtcTime.ToOffset(x.StoredAtUtc))).ToList();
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
        await using var userGate = await _writeCoordinator.AcquireResourceAsync(userId, ct);
        await using var charGate = await _writeCoordinator.AcquireCharacterAsync(actor.CharacterId, ct);

        var removed = await actor.ExecuteAsync<(ItemInstance? Item, SavedItemDto? Dto, InventoryAndBuildSnapshot? Build, long Version)>(s =>
        {
            var item = s.Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
                ?? s.Inventory.OverflowItems.FirstOrDefault(o => o.InstanceId == itemInstanceId);
            if (item == null) return (null, null, null, 0L);

            s.Inventory.RemoveItem(itemInstanceId);
            var dto = SaveManager.ToSavedItem(item);
            actor.MarkDirty();
            return (item, dto, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), actor.MutationVersion);
        }, ct);

        if (removed.Item == null || removed.Dto == null)
            return new(false, "Item not found in satchel.", 404);

        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            Guid stashId = Guid.NewGuid();
            db.AccountStashItems.Add(new AccountStashItemEntity
            {
                Id = stashId,
                UserId = userId,
                BaseItemId = removed.Item.BaseItem.Id,
                UniqueId = removed.Item.UniqueId,
                DisplayName = removed.Item.DisplayName,
                Slot = removed.Item.BaseItem.Slot.ToString(),
                Rarity = removed.Item.Rarity.ToString(),
                ItemLevel = removed.Item.ItemLevel,
                SavedItemJson = JsonSerializer.Serialize(removed.Dto, JsonOptions),
                StoredAtUtc = DateTime.UtcNow
            });
            db.EconomyAuditLogs.Add(NewAuditLog(
                "StashDeposit", userId, removed.Item.DisplayName,
                characterId: actor.CharacterId, itemInstanceId: itemInstanceId, referenceId: stashId));

            int nextVer = await PersistActorCharacterInTransactionAsync(db, actor, ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            if (nextVer > 0) actor.PersistedRowVersion = nextVer;
            actor.MarkSaved(removed.Version);
        }
        catch
        {
            await RestoreActorItemAsync(actor, removed.Item);
            throw;
        }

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

        var actor = owned.Value;
        await using var gate = await _writeCoordinator.AcquireResourceAsync(stashItemId, ct);
        await using var charGate = await _writeCoordinator.AcquireCharacterAsync(actor.CharacterId, ct);

        AccountStashItemEntity? row;
        SavedItemDto? dto;
        await using (var readDb = await _dbFactory.CreateDbContextAsync(ct))
        {
            row = await readDb.AccountStashItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == stashItemId, ct);
        }
        if (row == null) return new(false, "Stash item not found.", 404);
        if (row.UserId != userId) return new(false, "You do not own this stash item.", 403);
        dto = JsonSerializer.Deserialize<SavedItemDto>(row.SavedItemJson, JsonOptions);
        if (dto == null) return new(false, "Corrupt stash item payload.", 500);

        // Pre-validate & add to actor outside SQLite write transaction so DB write lock never waits on actor queue.
        var added = await actor.ExecuteAsync(s =>
        {
            var warnings = new List<string>();
            var inst = SaveManager.FromSavedItem(
                dto, s.Catalog.BaseItems, s.Catalog.Affixes, s.Catalog.UniqueItems,
                s.Catalog.Components, s.Catalog.MonsterInfrequents, warnings);
            if (inst == null) return (Item: (ItemInstance?)null, Build: (InventoryAndBuildSnapshot?)null, Version: 0L);

            s.Inventory.TryAddItem(inst);
            actor.MarkDirty();
            return (Item: (ItemInstance?)inst, Build: GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), Version: actor.MutationVersion);
        }, ct);

        if (added.Item == null)
            return new(false, "Failed to reconstruct item from stash.", 400);

        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            int deleted = await db.AccountStashItems
                .Where(x => x.Id == stashItemId && x.UserId == userId)
                .ExecuteDeleteAsync(ct);
            if (deleted != 1)
            {
                await tx.RollbackAsync(ct);
                await RemoveActorItemAsync(actor, added.Item.InstanceId);
                return new(false, "Stash item was already withdrawn.", 409);
            }

            db.EconomyAuditLogs.Add(NewAuditLog(
                "StashWithdraw", userId, row.DisplayName,
                characterId: actor.CharacterId, itemInstanceId: added.Item.InstanceId, referenceId: stashItemId));

            int nextVer = await PersistActorCharacterInTransactionAsync(db, actor, ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            if (nextVer > 0) actor.PersistedRowVersion = nextVer;
            actor.MarkSaved(added.Version);
        }
        catch
        {
            await RemoveActorItemAsync(actor, added.Item.InstanceId);
            throw;
        }

        return new(true, $"Withdrew {row.DisplayName} from shared stash.", 200, added.Build);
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
        if (!string.IsNullOrWhiteSpace(query))
        {
            string pattern = $"%{query.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DisplayName, pattern) || EF.Functions.Like(x.SellerCharacterName, pattern));
        }

        var rows = await q
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(100)
            .Select(x => new
            {
                x.Id, x.SellerUserId, x.SellerCharacterName, x.BaseItemId, x.UniqueId,
                x.DisplayName, x.Slot, x.Rarity, x.ItemLevel, x.PriceOrbType, x.PriceAmount,
                x.Status, x.CreatedAtUtc, x.SoldAtUtc
            })
            .ToListAsync(ct);

        return rows.Select(x => new MarketListingDto(
            x.Id, x.SellerUserId, x.SellerCharacterName, x.BaseItemId, x.UniqueId,
            x.DisplayName, x.Slot, x.Rarity, x.ItemLevel, x.PriceOrbType, x.PriceAmount,
            x.Status, UtcTime.ToOffset(x.CreatedAtUtc), UtcTime.ToOffset(x.SoldAtUtc))).ToList();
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
            return new(false, "Price must be between 1 and 9999 units.", 400);
        if (!CurrencyAliasResolver.TryResolveCanonicalId(orbType, out string canonicalId) ||
            !CurrencyAliasResolver.TryResolveLegacyOrb(canonicalId, out var orb))
            return new(false, $"Invalid currency '{orbType}'.", 400);
        string displayName = CurrencyAliasResolver.GetDisplayName(canonicalId);

        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        var actor = owned.Value;
        await using var userGate = await _writeCoordinator.AcquireResourceAsync(userId, ct);
        await using var charGate = await _writeCoordinator.AcquireCharacterAsync(actor.CharacterId, ct);

        var removed = await actor.ExecuteAsync<(ItemInstance? Item, SavedItemDto? Dto, string Seller, InventoryAndBuildSnapshot? Build, long Version)>(s =>
        {
            var item = s.Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
                ?? s.Inventory.OverflowItems.FirstOrDefault(o => o.InstanceId == itemInstanceId);
            if (item == null) return (null, null, string.Empty, null, 0L);

            s.Inventory.RemoveItem(itemInstanceId);
            var dto = SaveManager.ToSavedItem(item);
            actor.MarkDirty();
            return (item, dto, s.Player.Name, GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), actor.MutationVersion);
        }, ct);

        if (removed.Item == null || removed.Dto == null)
            return new(false, "Item not found in satchel.", 404);

        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            Guid listingId = Guid.NewGuid();
            db.MarketListings.Add(new MarketListingEntity
            {
                Id = listingId,
                SellerUserId = userId,
                SellerCharacterName = removed.Seller,
                BaseItemId = removed.Item.BaseItem.Id,
                UniqueId = removed.Item.UniqueId,
                DisplayName = removed.Item.DisplayName,
                Slot = removed.Item.BaseItem.Slot.ToString(),
                Rarity = removed.Item.Rarity.ToString(),
                ItemLevel = removed.Item.ItemLevel,
                SavedItemJson = JsonSerializer.Serialize(removed.Dto, JsonOptions),
                PriceOrbType = canonicalId,
                PriceAmount = priceAmount,
                Status = "Active",
                CreatedAtUtc = DateTime.UtcNow
            });
            db.EconomyAuditLogs.Add(NewAuditLog(
                "MarketList", userId, removed.Item.DisplayName,
                characterId: actor.CharacterId, itemInstanceId: itemInstanceId,
                orbType: canonicalId, referenceId: listingId));

            int nextVer = await PersistActorCharacterInTransactionAsync(db, actor, ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            if (nextVer > 0) actor.PersistedRowVersion = nextVer;
            actor.MarkSaved(removed.Version);
        }
        catch
        {
            await RestoreActorItemAsync(actor, removed.Item);
            throw;
        }

        return new(true, $"Listed {removed.Item.DisplayName} for {priceAmount} {displayName}.", 201, removed.Build);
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

        var actor = owned.Value;
        await using var gate = await _writeCoordinator.AcquireResourceAsync(listingId, ct);
        await using var charGate = await _writeCoordinator.AcquireCharacterAsync(actor.CharacterId, ct);

        MarketListingEntity? listing;
        await using (var readDb = await _dbFactory.CreateDbContextAsync(ct))
        {
            listing = await readDb.MarketListings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == listingId, ct);
        }
        if (listing == null) return new(false, "Listing not found.", 404);
        if (listing.Status != "Active") return new(false, "Listing is no longer active.", 409);
        if (listing.SellerUserId == userId) return new(false, "You cannot buy your own listing.", 400);
        if (!CurrencyAliasResolver.TryResolveCanonicalId(listing.PriceOrbType, out string canonicalId) ||
            !CurrencyAliasResolver.TryResolveLegacyOrb(canonicalId, out var orb))
            return new(false, "Listing currency is invalid.", 500);
        string currencyDisplay = CurrencyAliasResolver.GetDisplayName(canonicalId);
        int netPayout = (int)FlameCrystalEconomy.ComputeMarketNetPayout(listing.PriceAmount, FlameCrystalEconomy.DefaultMarketBurnFeePercent);
        int burnFee = Math.Max(0, listing.PriceAmount - netPayout);

        var dto = JsonSerializer.Deserialize<SavedItemDto>(listing.SavedItemJson, JsonOptions);
        if (dto == null) return new(false, "Corrupt listing item data.", 500);

        var now = DateTime.UtcNow;
        var purchase = await actor.ExecuteAsync(s =>
        {
            int balance = s.CurrencyStash.GetValueOrDefault(orb, 0);
            if (balance < listing.PriceAmount)
                return (Ok: false, Msg: $"Need {listing.PriceAmount} {currencyDisplay} (have {balance}).", Build: (InventoryAndBuildSnapshot?)null, Item: (ItemInstance?)null, Version: 0L);

            var warnings = new List<string>();
            var inst = SaveManager.FromSavedItem(
                dto, s.Catalog.BaseItems, s.Catalog.Affixes, s.Catalog.UniqueItems,
                s.Catalog.Components, s.Catalog.MonsterInfrequents, warnings);
            if (inst == null)
                return (Ok: false, Msg: "Failed to construct purchased item.", Build: (InventoryAndBuildSnapshot?)null, Item: (ItemInstance?)null, Version: 0L);

            s.CurrencyStash[orb] = balance - listing.PriceAmount;
            s.Inventory.TryAddItem(inst);
            actor.MarkDirty();
            string burnNote = burnFee > 0 ? $" (burn fee: {burnFee})" : string.Empty;
            return (Ok: true, Msg: $"Purchased {listing.DisplayName} for {listing.PriceAmount} {currencyDisplay}{burnNote}.", Build: GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), Item: (ItemInstance?)inst, Version: actor.MutationVersion);
        }, ct);

        if (!purchase.Ok)
            return new(false, purchase.Msg, 400);

        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            int updated = await db.MarketListings
                .Where(x => x.Id == listingId && x.Status == "Active" && x.SellerUserId != userId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "Sold")
                    .SetProperty(x => x.BuyerUserId, (Guid?)userId)
                    .SetProperty(x => x.SoldAtUtc, (DateTime?)now), ct);
            if (updated != 1)
            {
                await tx.RollbackAsync(ct);
                if (purchase.Item != null)
                    await RefundOrbsAndRemoveItemAsync(actor, orb, listing.PriceAmount, purchase.Item.InstanceId);
                return new(false, "Listing is no longer active.", 409);
            }

            db.PendingCurrencyPayouts.Add(new PendingCurrencyPayoutEntity
            {
                Id = Guid.NewGuid(),
                UserId = listing.SellerUserId,
                OrbType = canonicalId,
                Amount = netPayout,
                SourceDescription = burnFee > 0
                    ? $"Sold {listing.DisplayName} (net after {burnFee} burn)"
                    : $"Sold {listing.DisplayName}",
                CreatedAtUtc = now
            });
            db.EconomyAuditLogs.Add(NewAuditLog(
                "MarketBuy", userId, listing.DisplayName,
                characterId: actor.CharacterId, itemInstanceId: purchase.Item?.InstanceId,
                counterpartyUserId: listing.SellerUserId, orbType: canonicalId,
                orbDelta: -listing.PriceAmount, referenceId: listingId));
            if (burnFee > 0)
            {
                db.EconomyAuditLogs.Add(NewAuditLog(
                    "MarketBurn", userId, $"3% Market Burn ({listing.DisplayName})",
                    characterId: actor.CharacterId, counterpartyUserId: listing.SellerUserId,
                    orbType: canonicalId, orbDelta: -burnFee, referenceId: listingId));
            }

            int nextVer = await PersistActorCharacterInTransactionAsync(db, actor, ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            if (nextVer > 0) actor.PersistedRowVersion = nextVer;
            actor.MarkSaved(purchase.Version);
        }
        catch
        {
            if (purchase.Item != null)
                await RefundOrbsAndRemoveItemAsync(actor, orb, listing.PriceAmount, purchase.Item.InstanceId);
            throw;
        }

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

        var actor = owned.Value;
        await using var gate = await _writeCoordinator.AcquireResourceAsync(listingId, ct);
        await using var charGate = await _writeCoordinator.AcquireCharacterAsync(actor.CharacterId, ct);

        MarketListingEntity? listing;
        await using (var readDb = await _dbFactory.CreateDbContextAsync(ct))
        {
            listing = await readDb.MarketListings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == listingId, ct);
        }
        if (listing == null) return new(false, "Listing not found.", 404);
        if (listing.SellerUserId != userId) return new(false, "You do not own this listing.", 403);
        if (listing.Status != "Active") return new(false, "Listing is no longer active.", 409);

        var dto = JsonSerializer.Deserialize<SavedItemDto>(listing.SavedItemJson, JsonOptions);
        if (dto == null) return new(false, "Corrupt listing payload.", 500);

        // Reconstruct item BEFORE changing DB status so corrupt/missing definitions never destroy listed items.
        var res = await actor.ExecuteAsync(s =>
        {
            var warnings = new List<string>();
            var inst = SaveManager.FromSavedItem(
                dto, s.Catalog.BaseItems, s.Catalog.Affixes, s.Catalog.UniqueItems,
                s.Catalog.Components, s.Catalog.MonsterInfrequents, warnings);
            if (inst == null) return (Item: (ItemInstance?)null, Build: (InventoryAndBuildSnapshot?)null, Version: 0L);
            s.Inventory.TryAddItem(inst);
            actor.MarkDirty();
            return (Item: (ItemInstance?)inst, Build: GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), Version: actor.MutationVersion);
        }, ct);

        if (res.Item == null)
            return new(false, "Failed to reconstruct listed item.", 500);

        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            int updated = await db.MarketListings
                .Where(x => x.Id == listingId && x.SellerUserId == userId && x.Status == "Active")
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Cancelled"), ct);
            if (updated != 1)
            {
                await tx.RollbackAsync(ct);
                await RemoveActorItemAsync(actor, res.Item.InstanceId);
                return new(false, "Listing is no longer active.", 409);
            }

            db.EconomyAuditLogs.Add(NewAuditLog(
                "MarketCancel", userId, listing.DisplayName,
                characterId: actor.CharacterId, itemInstanceId: res.Item.InstanceId, referenceId: listingId));

            int nextVer = await PersistActorCharacterInTransactionAsync(db, actor, ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            if (nextVer > 0) actor.PersistedRowVersion = nextVer;
            actor.MarkSaved(res.Version);
        }
        catch
        {
            if (res.Item != null)
                await RemoveActorItemAsync(actor, res.Item.InstanceId);
            throw;
        }

        return new(true, $"Cancelled listing for {listing.DisplayName}.", 200, res.Build);
    }

    public async Task<IReadOnlyList<PendingPayoutDto>> ListPendingPayoutsAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var rows = await db.PendingCurrencyPayouts
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.ClaimedAtUtc == null)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.OrbType, x.Amount, x.SourceDescription, x.CreatedAtUtc })
            .ToListAsync(ct);
        return rows.Select(x => new PendingPayoutDto(
            x.Id, x.OrbType, x.Amount, x.SourceDescription, UtcTime.ToOffset(x.CreatedAtUtc))).ToList();
    }

    public async Task<EconomyActionResult> ClaimPayoutsAsync(
        Guid userId,
        Guid instanceId,
        CancellationToken ct = default)
    {
        var owned = _instances.GetOwnedActor(userId, instanceId);
        if (!owned.Success || owned.Value == null)
            return new(false, owned.ErrorMessage, owned.StatusCode);

        var actor = owned.Value;
        await using var gate = await _writeCoordinator.AcquireResourceAsync(userId, ct);
        await using var charGate = await _writeCoordinator.AcquireCharacterAsync(actor.CharacterId, ct);

        List<PendingCurrencyPayoutEntity> pending;
        await using (var readDb = await _dbFactory.CreateDbContextAsync(ct))
        {
            pending = await readDb.PendingCurrencyPayouts
                .AsNoTracking()
                .Where(x => x.UserId == userId && x.ClaimedAtUtc == null)
                .ToListAsync(ct);
        }

        if (pending.Count == 0)
            return new(true, "No pending sales payouts.", 200);

        var ids = pending.Select(x => x.Id).ToList();
        var now = DateTime.UtcNow;

        var credit = await actor.ExecuteAsync(s =>
        {
            foreach (var p in pending)
            {
                if (CurrencyAliasResolver.TryResolveLegacyOrb(p.OrbType, out var orb))
                {
                    s.CurrencyStash[orb] = s.CurrencyStash.GetValueOrDefault(orb, 0) + p.Amount;
                }
            }
            actor.MarkDirty();
            return (Build: GameSnapshotMapper.BuildInventoryAndBuild(s, actor.CharacterId), Version: actor.MutationVersion);
        }, ct);

        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            int updated = await db.PendingCurrencyPayouts
                .Where(x => ids.Contains(x.Id) && x.UserId == userId && x.ClaimedAtUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.ClaimedAtUtc, (DateTime?)now), ct);
            if (updated != ids.Count)
            {
                await tx.RollbackAsync(ct);
                await RevertPayoutCreditAsync(actor, pending);
                return new(false, "Payouts already claimed.", 409);
            }

            foreach (var p in pending)
            {
                db.EconomyAuditLogs.Add(NewAuditLog(
                    "PayoutClaim", userId, string.Empty,
                    characterId: actor.CharacterId, orbType: p.OrbType,
                    orbDelta: p.Amount, referenceId: p.Id));
            }

            int nextVer = await PersistActorCharacterInTransactionAsync(db, actor, ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            if (nextVer > 0) actor.PersistedRowVersion = nextVer;
            actor.MarkSaved(credit.Version);
        }
        catch
        {
            await RevertPayoutCreditAsync(actor, pending);
            throw;
        }

        return new(true, $"Claimed {pending.Count} market payout(s).", 200, credit.Build);
    }

    public async Task<EconomySummaryDto> GetEconomySummaryAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var listings = await db.MarketListings.AsNoTracking().Select(x => new { x.Status, x.PriceOrbType, x.PriceAmount }).ToListAsync(ct);
        int pendingPayouts = await db.PendingCurrencyPayouts.AsNoTracking().CountAsync(x => x.ClaimedAtUtc == null, ct);
        var burns = await db.EconomyAuditLogs.AsNoTracking()
            .Where(x => x.ActionType == "MarketBurn" && x.OrbType != null)
            .Select(x => new { OrbType = x.OrbType!, x.OrbDelta })
            .ToListAsync(ct);

        var volumeById = new Dictionary<string, (int Count, long Units, long Burned)>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in listings.Where(x => x.Status == "Sold"))
        {
            string id = CurrencyAliasResolver.TryResolveCanonicalId(l.PriceOrbType, out string resolved) ? resolved : l.PriceOrbType;
            var cur = volumeById.GetValueOrDefault(id);
            volumeById[id] = (cur.Count + 1, cur.Units + l.PriceAmount, cur.Burned);
        }
        foreach (var b in burns)
        {
            string id = CurrencyAliasResolver.TryResolveCanonicalId(b.OrbType, out string resolved) ? resolved : b.OrbType;
            var cur = volumeById.GetValueOrDefault(id);
            volumeById[id] = (cur.Count, cur.Units, cur.Burned + Math.Abs((long)b.OrbDelta));
        }

        long totalVolDust = 0;
        long totalBurnDust = 0;
        var breakdown = new List<EconomyCurrencyBreakdownDto>();
        foreach (var (id, stats) in volumeById.OrderByDescending(kv => kv.Value.Units))
        {
            long unitDust = Math.Max(1L, FlameCrystalEconomy.GetSubunitValue(id));
            long volDust = stats.Units * unitDust;
            long burnDust = stats.Burned * unitDust;
            totalVolDust += volDust;
            totalBurnDust += burnDust;
            breakdown.Add(new EconomyCurrencyBreakdownDto(
                id,
                CurrencyAliasResolver.GetDisplayName(id),
                stats.Count,
                stats.Units,
                stats.Burned,
                volDust,
                burnDust));
        }

        return new EconomySummaryDto(
            listings.Count(x => x.Status == "Active"),
            listings.Count(x => x.Status == "Sold"),
            pendingPayouts,
            FlameCrystalEconomy.DefaultMarketBurnFeePercent,
            totalVolDust,
            totalBurnDust,
            FlameCrystalEconomy.FormatFlameCrystals(totalVolDust),
            FlameCrystalEconomy.FormatFlameCrystals(totalBurnDust),
            breakdown);
    }

    public async Task<IReadOnlyList<EconomyAuditLogDto>> GetRecentAuditLogsAsync(int limit = 100, CancellationToken ct = default)
    {
        int take = Math.Clamp(limit, 1, 500);
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var rows = await db.EconomyAuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(take)
            .Select(x => new
            {
                x.Id, x.ActionType, x.ActorUserId, x.CounterpartyUserId, x.CharacterId,
                x.ItemInstanceId, x.ItemDisplayName, x.OrbType, x.OrbDelta, x.ReferenceId, x.CreatedAtUtc
            })
            .ToListAsync(ct);
        return rows.Select(x => new EconomyAuditLogDto(
            x.Id, x.ActionType, x.ActorUserId, x.CounterpartyUserId, x.CharacterId,
            x.ItemInstanceId, x.ItemDisplayName, x.OrbType, x.OrbDelta, x.ReferenceId, UtcTime.ToOffset(x.CreatedAtUtc))).ToList();
    }

    private static EconomyAuditLogEntity NewAuditLog(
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

    private async Task<int> PersistActorCharacterInTransactionAsync(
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

    private Task RestoreActorItemAsync(GameInstanceActor actor, ItemInstance item)
        => actor.ExecuteAsync(s =>
        {
            s.Inventory.TryAddItem(item);
            actor.MarkDirty();
            return true;
        }, CancellationToken.None);

    private Task RemoveActorItemAsync(GameInstanceActor actor, Guid itemInstanceId)
        => actor.ExecuteAsync(s =>
        {
            s.Inventory.RemoveItem(itemInstanceId);
            actor.MarkDirty();
            return true;
        }, CancellationToken.None);

    private Task RefundOrbsAndRemoveItemAsync(GameInstanceActor actor, CurrencyOrbType orb, int amount, Guid itemInstanceId)
        => actor.ExecuteAsync(s =>
        {
            s.CurrencyStash[orb] = s.CurrencyStash.GetValueOrDefault(orb, 0) + amount;
            if (!s.Inventory.RemoveItem(itemInstanceId))
            {
                foreach (var kv in s.Equipment.EquippedItems.Where(e => e.Value.InstanceId == itemInstanceId).ToList())
                    s.Equipment.Unequip(kv.Key, s.Player);
            }
            actor.MarkDirty();
            return true;
        }, CancellationToken.None);

    private Task RevertPayoutCreditAsync(GameInstanceActor actor, IReadOnlyList<PendingCurrencyPayoutEntity> payouts)
        => actor.ExecuteAsync(s =>
        {
            foreach (var p in payouts)
            {
                if (CurrencyAliasResolver.TryResolveLegacyOrb(p.OrbType, out var orb))
                {
                    s.CurrencyStash[orb] = Math.Max(0, s.CurrencyStash.GetValueOrDefault(orb, 0) - p.Amount);
                }
            }
            actor.MarkDirty();
            return true;
        }, CancellationToken.None);
}
