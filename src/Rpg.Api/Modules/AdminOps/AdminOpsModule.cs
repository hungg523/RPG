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
        admin.MapGet("/economy/audit", async (int? limit, SocialEconomyService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetRecentAuditLogsAsync(limit ?? 100, ct))).Produces<IReadOnlyList<EconomyAuditLogDto>>(200);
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
        if (app is WebApplication wa && wa.Environment.IsDevelopment())
            app.MapPost("/api/v1/admin/dev/promote-self", async (ClaimsPrincipal principal, IDbContextFactory<RpgDbContext> factory, CancellationToken ct) =>
            {
                var userId = principal.GetRequiredUserId();
                await using var db = await factory.CreateDbContextAsync(ct); var user = await db.Users.FindAsync([userId], ct); if (user is null) return Results.NotFound();
                user.Role = "Admin"; await db.SaveChangesAsync(ct); return Results.Ok(new Rpg.Application.Contracts.DevPromoteSelfResponseDto(userId, "Admin", "Re-login to receive an Admin JWT."));
            }).RequireAuthorization().Produces<Rpg.Application.Contracts.DevPromoteSelfResponseDto>(200);
    }
}
