using Microsoft.EntityFrameworkCore;
using Rpg.Api.Data;
using Rpg.Core.Items;

namespace Rpg.Api.Services.Economy;

internal sealed class EconomyAuditService
{
    private readonly IDbContextFactory<RpgDbContext> _dbFactory;

    public EconomyAuditService(IDbContextFactory<RpgDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<EconomySummaryDto> GetEconomySummaryAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var listings = await db.MarketListings.AsNoTracking()
            .Select(x => new { x.Status, x.PriceOrbType, x.PriceAmount })
            .ToListAsync(ct);
        int pendingPayouts = await db.PendingCurrencyPayouts.AsNoTracking()
            .CountAsync(x => x.ClaimedAtUtc == null, ct);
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

        long totalVolDust = 0, totalBurnDust = 0;
        var breakdown = new List<EconomyCurrencyBreakdownDto>();
        foreach (var (id, stats) in volumeById.OrderByDescending(kv => kv.Value.Units))
        {
            long unitDust = Math.Max(1L, FlameCrystalEconomy.GetSubunitValue(id));
            long volDust = stats.Units * unitDust;
            long burnDust = stats.Burned * unitDust;
            totalVolDust += volDust;
            totalBurnDust += burnDust;
            breakdown.Add(new EconomyCurrencyBreakdownDto(
                id, CurrencyAliasResolver.GetDisplayName(id), stats.Count, stats.Units, stats.Burned, volDust, burnDust));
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
}
