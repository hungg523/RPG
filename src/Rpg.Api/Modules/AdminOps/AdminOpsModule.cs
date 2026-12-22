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
            return Results.Ok(new { canConnect, dbConnected = canConnect, quickCheck, databaseBytes = size, walBytes = walSize,
                users = await db.Users.CountAsync(ct), characters = await db.Characters.CountAsync(ct),
                activeMarketListings = await db.MarketListings.CountAsync(x => x.Status == "Active", ct),
                pendingPayouts = await db.PendingCurrencyPayouts.CountAsync(x => x.ClaimedAtUtc == null, ct),
                liveEvents = await db.LiveEvents.CountAsync(ct), economyAuditLogs = await db.EconomyAuditLogs.CountAsync(ct),
                hub = guard.GetMetrics(), instances = instances.GetHealthSummary(), modules = registry.OrderedModules.Select(m => m.ModuleId),
                workingSetMb = process.WorkingSet64 / 1024d / 1024d, uptimeSeconds = (DateTime.UtcNow - process.StartTime.ToUniversalTime()).TotalSeconds });
        });
        admin.MapPost("/db/checkpoint", async (IDbContextFactory<RpgDbContext> factory, CancellationToken ct) => { await using var db = await factory.CreateDbContextAsync(ct); if (!db.Database.IsSqlite()) return Results.BadRequest(new { error = "SQLite only." }); await db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);", ct); return Results.Ok(new { status = "ok" }); });
        admin.MapGet("/db/audit-saves", async (CharacterPersistenceService service, CancellationToken ct) => Results.Ok(await service.AuditAllCharacterSavesAsync(ct)));
        admin.MapGet("/economy/summary", async (SocialEconomyService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetEconomySummaryAsync(ct)));
        admin.MapGet("/economy/audit", async (int? limit, IDbContextFactory<RpgDbContext> factory, CancellationToken ct) =>
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            int take = Math.Clamp(limit ?? 100, 1, 500);
            if (db.Database.IsSqlite())
            {
                var all = await db.EconomyAuditLogs.AsNoTracking().ToArrayAsync(ct);
                return Results.Ok(all.OrderByDescending(x => x.CreatedAtUtc).Take(take).ToArray());
            }
            return Results.Ok(await db.EconomyAuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(take).ToArrayAsync(ct));
        });
        if (app is WebApplication wa && wa.Environment.IsDevelopment())
            app.MapPost("/api/v1/admin/dev/promote-self", async (ClaimsPrincipal principal, IDbContextFactory<RpgDbContext> factory, CancellationToken ct) =>
            {
                var userId = principal.GetRequiredUserId();
                await using var db = await factory.CreateDbContextAsync(ct); var user = await db.Users.FindAsync([userId], ct); if (user is null) return Results.NotFound();
                user.Role = "Admin"; await db.SaveChangesAsync(ct); return Results.Ok(new { userId, role = "Admin", message = "Re-login to receive an Admin JWT." });
            }).RequireAuthorization();
    }
}
