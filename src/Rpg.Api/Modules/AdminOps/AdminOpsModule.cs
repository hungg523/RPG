using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rpg.Api.Auth;
using Rpg.Api.Data;
using Rpg.Api.Modules.Kernel;
using Rpg.Api.Modules.WorldRuntime;
using Rpg.Api.Services;
using Rpg.Content;
using Contracts = Rpg.Application.Contracts;

namespace Rpg.Api.Modules.AdminOps;

public sealed class AdminOpsModule : IRpgApiModule
{
    public string ModuleId => "admin-ops"; public string Version => "1.0.0"; public int Order => 110;
    public IReadOnlyList<string> OwnedTablePrefixes => ["op_"]; public IReadOnlyList<string> Dependencies => ["identity", "characters", "world-runtime"];
    public void RegisterServices(IServiceCollection services, IConfiguration configuration) { }
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/v1/admin").RequireAuthorization(p => p.RequireRole("Admin")).RequireRateLimiting("api");
        admin.MapGet("/health/deep", async (IDbContextFactory<RpgDbContext> factory, GameHubGuardFilter guard, GameInstanceManager instances, RpgApiModuleRegistry registry, CancellationToken ct) =>
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            bool canConnect = await db.Database.CanConnectAsync(ct); string? quickCheck = null;
            var conn = db.Database.GetDbConnection(); string path = conn.DataSource;
            if (canConnect && db.Database.IsSqlite())
            {
                bool shouldClose = conn.State != System.Data.ConnectionState.Open;
                if (shouldClose) await conn.OpenAsync(ct);
                try
                {
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = "PRAGMA quick_check;";
                    quickCheck = (await cmd.ExecuteScalarAsync(ct))?.ToString();
                }
                finally
                {
                    if (shouldClose) await conn.CloseAsync();
                }
            }
            long size = File.Exists(path) ? new FileInfo(path).Length : 0; long walSize = File.Exists(path + "-wal") ? new FileInfo(path + "-wal").Length : 0;
            var process = Process.GetCurrentProcess();
            var hubMetrics = guard.GetMetrics();
            var instSummary = instances.GetHealthSummary();
            return Results.Ok(new Rpg.Application.Contracts.DeepHealthResponseDto(
                canConnect,
                canConnect,
                quickCheck,
                size,
                walSize,
                await db.Users.CountAsync(ct),
                await db.Characters.CountAsync(ct),
                await db.MarketListings.CountAsync(x => x.Status == "Active", ct),
                await db.PendingCurrencyPayouts.CountAsync(x => x.ClaimedAtUtc == null, ct),
                await db.LiveEvents.CountAsync(ct),
                await db.EconomyAuditLogs.CountAsync(ct),
                new Rpg.Application.Contracts.AdminHubMetricsDto(hubMetrics.ActiveConnections, hubMetrics.RateLimitedCalls, hubMetrics.RejectedInvalidPayloads),
                new Rpg.Application.Contracts.AdminInstanceSummaryDto(instSummary.ActiveInstances, instSummary.TotalConnectedClients, instSummary.AvgTickMs, instSummary.MaxTickMs, instSummary.TotalDroppedBroadcasts),
                registry.OrderedModules.Select(m => m.ModuleId).ToArray(),
                process.WorkingSet64 / 1024d / 1024d,
                (DateTime.UtcNow - process.StartTime.ToUniversalTime()).TotalSeconds));
        }).Produces<Rpg.Application.Contracts.DeepHealthResponseDto>(200);
        admin.MapPost("/db/checkpoint", async (IDbContextFactory<RpgDbContext> factory, CancellationToken ct) => { await using var db = await factory.CreateDbContextAsync(ct); if (!db.Database.IsSqlite()) return Results.BadRequest(new { error = "SQLite only." }); await db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);", ct); return Results.Ok(new Rpg.Application.Contracts.StatusMessageDto("ok")); }).Produces<Rpg.Application.Contracts.StatusMessageDto>(200);
        admin.MapGet("/db/audit-saves", async (CharacterPersistenceService service, CancellationToken ct) => Results.Ok(await service.AuditAllCharacterSavesAsync(ct))).Produces<CharacterSaveAuditSummaryDto>(200);
        admin.MapGet("/economy/summary", async (SocialEconomyService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetEconomySummaryAsync(ct))).Produces<EconomySummaryDto>(200);
        admin.MapGet("/economy/audit", GetEconomyAuditAsync).Produces<IReadOnlyList<EconomyAuditLogDto>>(200);
        admin.MapGet("/server/status", (ServerLifecycleState lifecycle, GameInstanceManager instances) =>
            Results.Ok(lifecycle.GetSnapshot(instances.ActiveInstanceCount)))
            .Produces<Rpg.Application.Contracts.ServerStatusDto>(200);
        admin.MapPost("/server/start", (ClaimsPrincipal principal, ServerLifecycleState lifecycle, GameInstanceManager instances) =>
        {
            string actorName = principal.FindFirst(ClaimTypes.Name)?.Value ?? principal.Identity?.Name ?? "Admin";
            var status = lifecycle.SetState(true, null, actorName, instances.ActiveInstanceCount);
            return Results.Ok(new Rpg.Application.Contracts.ServerControlActionResponseDto(
                status, 0, "Server started and accepting players."));
        }).Produces<Rpg.Application.Contracts.ServerControlActionResponseDto>(200);
        admin.MapPost("/server/stop", async (HttpContext http, ClaimsPrincipal principal, ServerLifecycleState lifecycle, GameInstanceManager instances, CancellationToken ct) =>
        {
            Rpg.Application.Contracts.ServerStopRequestDto? req = null;
            if (http.Request.ContentLength > 0 &&
                (http.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) ?? false))
            {
                req = await http.Request.ReadFromJsonAsync<Rpg.Application.Contracts.ServerStopRequestDto>(cancellationToken: ct);
            }
            bool drainInstances = req?.DrainInstances ?? true;
            string? reason = req?.Reason;
            string actorName = principal.FindFirst(ClaimTypes.Name)?.Value ?? principal.Identity?.Name ?? "Admin";
            lifecycle.SetState(false, reason, actorName, instances.ActiveInstanceCount);
            int drained = drainInstances ? await instances.DrainAllInstancesAsync(reason, ct) : 0;
            var status = lifecycle.GetSnapshot(instances.ActiveInstanceCount);
            return Results.Ok(new Rpg.Application.Contracts.ServerControlActionResponseDto(
                status, drained, $"Server stopped for maintenance. Drained {drained} active instance(s)."));
        }).Produces<Rpg.Application.Contracts.ServerControlActionResponseDto>(200);
        MapServerManagementEndpoints(admin);
        if (app is WebApplication wa && wa.Environment.IsDevelopment())
            app.MapPost("/api/v1/admin/dev/promote-self", async (ClaimsPrincipal principal, IDbContextFactory<RpgDbContext> factory, CancellationToken ct) =>
            {
                var userId = principal.GetRequiredUserId();
                await using var db = await factory.CreateDbContextAsync(ct); var user = await db.Users.FindAsync([userId], ct); if (user is null) return Results.NotFound();
                user.Role = "Admin"; await db.SaveChangesAsync(ct); return Results.Ok(new Rpg.Application.Contracts.DevPromoteSelfResponseDto(userId, "Admin", "Re-login to receive an Admin JWT."));
            }).RequireAuthorization().Produces<Rpg.Application.Contracts.DevPromoteSelfResponseDto>(200);
    }

    private static readonly string[] AssignableRoles = ["Player", "Admin"];

    private static void MapServerManagementEndpoints(RouteGroupBuilder admin)
    {
        admin.MapGet("/instances", async (GameInstanceManager instances, CancellationToken ct) =>
            Results.Ok(await instances.GetActiveInstanceDetailsAsync(ct)))
            .Produces<IReadOnlyList<Contracts.AdminInstanceDetailDto>>(200);
        admin.MapPost("/instances/{instanceId:guid}/save", SaveInstanceAsync)
            .Produces<Contracts.AdminActionResultDto>(200).Produces(404);
        admin.MapPost("/instances/{instanceId:guid}/drain", DrainInstanceAsync)
            .Produces<Contracts.AdminActionResultDto>(200).Produces(404);
        admin.MapGet("/users", ListUsersAsync).Produces<IReadOnlyList<Contracts.AdminUserSummaryDto>>(200);
        admin.MapPatch("/users/{userId:guid}/role", UpdateUserRoleAsync)
            .Produces<Contracts.AdminActionResultDto>(200).Produces(400).Produces(404);
        admin.MapPost("/users/{userId:guid}/kick", KickUserAsync)
            .Produces<Contracts.AdminActionResultDto>(200).Produces(404);
        admin.MapGet("/catalog/overview", (ContentRegistry catalog) => Results.Ok(BuildCatalogOverview(catalog)))
            .Produces<Contracts.AdminCatalogOverviewDto>(200);
        admin.MapGet("/economy/listings", ListMarketListingsAsync).Produces<IReadOnlyList<Contracts.AdminMarketListingDto>>(200);
        admin.MapPost("/economy/listings/{listingId:guid}/cancel", CancelMarketListingAsync)
            .Produces<Contracts.AdminActionResultDto>(200).Produces(404).Produces(409);
    }

    private static async Task<IResult> SaveInstanceAsync(Guid instanceId, GameInstanceManager instances, CancellationToken ct)
    {
        if (!instances.HasInstance(instanceId))
            return Results.NotFound(new Contracts.AdminActionResultDto(false, "Active game instance not found."));
        bool saved = await instances.SaveInstanceAsync(instanceId, ct);
        return Results.Ok(saved
            ? new Contracts.AdminActionResultDto(true, $"Instance {instanceId:N} saved.")
            : new Contracts.AdminActionResultDto(false, $"Instance {instanceId:N} was not saved (evicted or concurrency conflict)."));
    }

    private static async Task<IResult> DrainInstanceAsync(Guid instanceId, HttpContext http, GameInstanceManager instances, CancellationToken ct)
    {
        var req = await ReadOptionalJsonAsync<Contracts.AdminReasonRequestDto>(http, ct);
        bool drained = await instances.DrainSingleInstanceAsync(instanceId, req?.Reason, ct);
        return drained
            ? Results.Ok(new Contracts.AdminActionResultDto(true, $"Instance {instanceId:N} saved and drained."))
            : Results.NotFound(new Contracts.AdminActionResultDto(false, "Active game instance not found."));
    }

    private static async Task<T?> ReadOptionalJsonAsync<T>(HttpContext http, CancellationToken ct) where T : class
    {
        bool hasJsonBody = http.Request.ContentLength > 0 &&
            (http.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) ?? false);
        return hasJsonBody ? await http.Request.ReadFromJsonAsync<T>(cancellationToken: ct) : null;
    }

    private static async Task<IResult> ListUsersAsync(
        string? search, string? role, int? limit,
        IDbContextFactory<RpgDbContext> factory, GameInstanceManager instances, CancellationToken ct)
    {
        int take = Math.Clamp(limit ?? 50, 1, 200);
        await using var db = await factory.CreateDbContextAsync(ct);
        IQueryable<UserEntity> query = db.Users.AsNoTracking().Include(u => u.Characters);
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(u => u.Username.ToLower().Contains(term) ||
                                     u.Email.ToLower().Contains(term) ||
                                     u.Characters.Any(c => c.Name.ToLower().Contains(term)));
        }
        if (!string.IsNullOrWhiteSpace(role))
        {
            string roleTerm = role.Trim().ToLower();
            query = query.Where(u => u.Role.ToLower() == roleTerm);
        }

        var users = await query.OrderByDescending(u => u.CreatedAtUtc).Take(take).ToListAsync(ct);
        var result = users.Select(u => ToUserSummary(u, instances.CountActiveInstancesForUser(u.Id))).ToArray();
        return Results.Ok(result);
    }

    private static Contracts.AdminUserSummaryDto ToUserSummary(UserEntity user, int activeInstances)
    {
        var characters = user.Characters
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Select(c => new Contracts.AdminCharacterSummaryDto(
                c.Id, c.Name, c.Archetype, c.Level, c.CurrentAreaId, c.HighestEndgameTier,
                c.HighestSpireFloor, c.PlaytimeSeconds, UtcTime.ToOffset(c.UpdatedAtUtc)))
            .ToArray();
        return new Contracts.AdminUserSummaryDto(
            user.Id, user.Username, user.Email, user.Role, UtcTime.ToOffset(user.CreatedAtUtc),
            characters.Length, activeInstances, activeInstances > 0, characters);
    }

    private static async Task<IResult> UpdateUserRoleAsync(
        Guid userId, Contracts.AdminUpdateUserRoleRequestDto req, ClaimsPrincipal principal,
        IDbContextFactory<RpgDbContext> factory, CancellationToken ct)
    {
        string? newRole = AssignableRoles.FirstOrDefault(r => r.Equals(req.Role?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (newRole is null)
            return Results.BadRequest(new Contracts.AdminActionResultDto(false, "Role must be 'Player' or 'Admin'."));
        if (userId == principal.GetRequiredUserId() && newRole != "Admin")
            return Results.BadRequest(new Contracts.AdminActionResultDto(false, "You cannot demote your own account."));

        await using var db = await factory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return Results.NotFound(new Contracts.AdminActionResultDto(false, "User not found."));
        if (user.Role == newRole)
            return Results.Ok(new Contracts.AdminActionResultDto(true, $"{user.Username} already has role {newRole}."));

        user.Role = newRole;
        await db.SaveChangesAsync(ct);
        return Results.Ok(new Contracts.AdminActionResultDto(true, $"{user.Username} is now {newRole}. Takes effect on next login."));
    }

    private static async Task<IResult> KickUserAsync(
        Guid userId, HttpContext http, IDbContextFactory<RpgDbContext> factory, GameInstanceManager instances, CancellationToken ct)
    {
        var req = await ReadOptionalJsonAsync<Contracts.AdminReasonRequestDto>(http, ct);
        await using var db = await factory.CreateDbContextAsync(ct);
        var username = await db.Users.Where(u => u.Id == userId).Select(u => u.Username).FirstOrDefaultAsync(ct);
        if (username is null)
            return Results.NotFound(new Contracts.AdminActionResultDto(false, "User not found."));

        var now = DateTime.UtcNow;
        int revoked = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, now), ct);
        int drained = await instances.KickUserInstancesAsync(userId, req?.Reason, ct);
        return Results.Ok(new Contracts.AdminActionResultDto(true,
            $"Kicked {username}: revoked {revoked} refresh token(s), drained {drained} instance(s)."));
    }

    private static Contracts.AdminCatalogOverviewDto BuildCatalogOverview(ContentRegistry catalog)
    {
        var report = ContentValidator.Validate(catalog, strictSliceCounts: false);
        var packs = Rpg.Core.AI.RareAffixPackCatalog.DefaultPacks;
        var counts = new Contracts.AdminCatalogCountsDto(
            catalog.Monsters.Count, catalog.MonsterMods.Count, packs.Count, catalog.Affixes.Count,
            catalog.MapModifiers.Count, catalog.BaseItems.Count, catalog.UniqueItems.Count, catalog.Skills.Count,
            catalog.Supports.Count, catalog.Maps.Count, catalog.Quests.Count, catalog.Npcs.Count, catalog.LoreEntries.Count);

        var monsterMods = catalog.MonsterModPool.Select(m => new Contracts.AdminMonsterModSummaryDto(
            m.Id, Rpg.Core.Common.Loc.Key(m.Name), m.Scope.ToString(), m.Weight, m.MinAreaLevel, m.RewardBonusMultiplier,
            m.AllowedTags, m.ExcludedModIds, FormatModifiers(m.Modifiers))).ToArray();
        var rarePacks = packs.Select(p => new Contracts.AdminRarePackSummaryDto(
            p.PackId, Rpg.Core.Common.Loc.Key(p.NameKey), p.TelegraphColorHex, Rpg.Core.Common.Loc.Key(p.CounterplayHintKey),
            p.MaxEhpMultiplierCap, p.PreferredScopes.Select(s => s.ToString()).ToArray(), FormatModifiers(p.PackAuraModifiers))).ToArray();
        var mapModifiers = catalog.MapModifierPool.Select(m => new Contracts.AdminMapModifierSummaryDto(
            m.Id, Rpg.Core.Common.Loc.Key(m.NameKey), m.Scope.ToString(), m.Weight, FormatModifier(m.Modifier))).ToArray();
        var affixes = catalog.AffixPool.Select(a => new Contracts.AdminAffixSummaryDto(
            a.Id, Rpg.Core.Common.Loc.Key(a.DisplayName), a.Slot.ToString(), a.Scope.ToString(), a.StatGroup,
            a.Weight, a.Tags, FormatAffixTiers(a))).ToArray();

        string hash = string.IsNullOrEmpty(catalog.ContentHash) ? catalog.ComputeContentHash() : catalog.ContentHash;
        return new Contracts.AdminCatalogOverviewDto(
            catalog.SchemaVersion, catalog.ContentVersion, hash, catalog.DataSource, catalog.IsFrozen,
            report.Passed, report.Errors.Count, report.Warnings.Count, report.Warnings,
            counts, monsterMods, rarePacks, mapModifiers, affixes);
    }

    /// <summary>Condenses affix tiers, e.g. "T4..T1 (iLv 1..60): +15..95 Health" or "T4..T1 (iLv 1..60): +10..65% DamageMultiplier".</summary>
    private static string FormatAffixTiers(Rpg.Core.Items.AffixData a)
    {
        var t = a.ModifierTemplate;
        if (a.Tiers.Count == 0) return FormatModifier(t);

        var lowTier = a.Tiers.MaxBy(x => x.TierNumber)!;
        var highTier = a.Tiers.MinBy(x => x.TierNumber)!;
        float min = a.Tiers.Min(x => x.Min);
        float max = a.Tiers.Max(x => x.Max);
        string header = $"T{lowTier.TierNumber}..T{highTier.TierNumber} (iLv {a.Tiers.Min(x => x.ItemLevel)}..{a.Tiers.Max(x => x.ItemLevel)})";
        bool percent = t.Mode is not Rpg.Core.Stats.ModifierMode.Added;
        float scale = percent ? 100f : 1f;
        string range = $"{min * scale:0.##}..{max * scale:0.##}{(percent ? "%" : string.Empty)}";
        string body = t.Mode switch
        {
            Rpg.Core.Stats.ModifierMode.Added or Rpg.Core.Stats.ModifierMode.Increased => $"{(min >= 0 ? "+" : string.Empty)}{range} {t.Type}",
            Rpg.Core.Stats.ModifierMode.Reduced => $"-{range} {t.Type}",
            Rpg.Core.Stats.ModifierMode.More => $"{range} more {t.Type}",
            Rpg.Core.Stats.ModifierMode.Less => $"{range} less {t.Type}",
            _ => $"{range} {t.Type}"
        };
        return $"{header}: {body}";
    }

    private static string FormatModifiers(IEnumerable<Rpg.Core.Modifiers.Modifier> modifiers)
        => string.Join(", ", modifiers.Select(FormatModifier));

    /// <summary>Formats a modifier for admin display, e.g. "+20 AllElementalResistance" or "+35% Health".</summary>
    private static string FormatModifier(Rpg.Core.Modifiers.Modifier m)
    {
        float pct = m.Value * 100f;
        return m.Mode switch
        {
            Rpg.Core.Stats.ModifierMode.Added => $"{(m.Value >= 0 ? "+" : string.Empty)}{m.Value:0.##} {m.Type}",
            Rpg.Core.Stats.ModifierMode.Increased => $"{(pct >= 0 ? "+" : string.Empty)}{pct:0.##}% {m.Type}",
            Rpg.Core.Stats.ModifierMode.Reduced => $"-{Math.Abs(pct):0.##}% {m.Type}",
            Rpg.Core.Stats.ModifierMode.More => $"{pct:0.##}% more {m.Type}",
            Rpg.Core.Stats.ModifierMode.Less => $"{pct:0.##}% less {m.Type}",
            _ => $"{m.Value:0.##} {m.Type}"
        };
    }

    private static async Task<IResult> ListMarketListingsAsync(
        string? status, int? limit, IDbContextFactory<RpgDbContext> factory, CancellationToken ct)
    {
        int take = Math.Clamp(limit ?? 100, 1, 500);
        string statusFilter = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim();
        await using var db = await factory.CreateDbContextAsync(ct);
        IQueryable<MarketListingEntity> query = db.MarketListings.AsNoTracking();
        if (!statusFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            string lowered = statusFilter.ToLower();
            query = query.Where(x => x.Status.ToLower() == lowered);
        }

        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).Take(take).ToListAsync(ct);
        var result = rows.Select(x => new Contracts.AdminMarketListingDto(
            x.Id, x.SellerUserId, x.SellerCharacterName, x.DisplayName, x.BaseItemId, x.Slot, x.Rarity,
            x.ItemLevel, x.PriceOrbType, x.PriceAmount, x.Status,
            UtcTime.ToOffset(x.CreatedAtUtc), UtcTime.ToOffset(x.SoldAtUtc))).ToArray();
        return Results.Ok(result);
    }

    private static async Task<IResult> CancelMarketListingAsync(
        Guid listingId, ClaimsPrincipal principal, IDbContextFactory<RpgDbContext> factory, CancellationToken ct)
    {
        Guid adminUserId = principal.GetRequiredUserId();
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var listing = await db.MarketListings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == listingId, ct);
        if (listing is null)
            return Results.NotFound(new Contracts.AdminActionResultDto(false, "Listing not found."));
        if (listing.Status != "Active")
            return Results.Conflict(new Contracts.AdminActionResultDto(false, $"Listing is not active (status: {listing.Status})."));

        // Conditional update guards against a concurrent purchase/cancel flipping the status after our read.
        int updated = await db.MarketListings
            .Where(x => x.Id == listingId && x.Status == "Active")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Cancelled"), ct);
        if (updated != 1)
        {
            await tx.RollbackAsync(ct);
            return Results.Conflict(new Contracts.AdminActionResultDto(false, "Listing is no longer active."));
        }

        var now = DateTime.UtcNow;
        db.AccountStashItems.Add(new AccountStashItemEntity
        {
            Id = Guid.NewGuid(),
            UserId = listing.SellerUserId,
            BaseItemId = listing.BaseItemId,
            UniqueId = listing.UniqueId,
            DisplayName = listing.DisplayName,
            Slot = listing.Slot,
            Rarity = listing.Rarity,
            ItemLevel = listing.ItemLevel,
            SavedItemJson = listing.SavedItemJson,
            StoredAtUtc = now
        });
        db.EconomyAuditLogs.Add(new EconomyAuditLogEntity
        {
            Id = Guid.NewGuid(),
            ActionType = "AdminCancelListing",
            ActorUserId = adminUserId,
            CounterpartyUserId = listing.SellerUserId,
            ItemDisplayName = listing.DisplayName,
            OrbType = listing.PriceOrbType,
            OrbDelta = 0,
            ReferenceId = listing.Id,
            CreatedAtUtc = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new Contracts.AdminActionResultDto(true,
            $"Cancelled listing '{listing.DisplayName}' and returned the item to the seller's account stash."));
    }

    private static async Task<IResult> GetEconomyAuditAsync(
        int? limit, string? actionType, string? search,
        SocialEconomyService svc, IDbContextFactory<RpgDbContext> factory, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(actionType) && string.IsNullOrWhiteSpace(search))
            return Results.Ok(await svc.GetRecentAuditLogsAsync(limit ?? 100, ct));

        int take = Math.Clamp(limit ?? 100, 1, 500);
        await using var db = await factory.CreateDbContextAsync(ct);
        IQueryable<EconomyAuditLogEntity> query = db.EconomyAuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(actionType))
        {
            string action = actionType.Trim().ToLower();
            query = query.Where(x => x.ActionType.ToLower() == action);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            // ReferenceId is a Guid column: match by exact id (D or N format) rather than provider-specific text casts.
            Guid? refId = Guid.TryParse(term, out var parsed) ? parsed : null;
            query = query.Where(x => x.ItemDisplayName.ToLower().Contains(term) ||
                                     x.ActionType.ToLower().Contains(term) ||
                                     (x.OrbType != null && x.OrbType.ToLower().Contains(term)) ||
                                     (refId != null && x.ReferenceId == refId));
        }

        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).Take(take).ToListAsync(ct);
        var result = rows.Select(x => new EconomyAuditLogDto(
            x.Id, x.ActionType, x.ActorUserId, x.CounterpartyUserId, x.CharacterId,
            x.ItemInstanceId, x.ItemDisplayName, x.OrbType, x.OrbDelta, x.ReferenceId,
            UtcTime.ToOffset(x.CreatedAtUtc))).ToArray();
        return Results.Ok(result);
    }
}
