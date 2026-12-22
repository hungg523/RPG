using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Rpg.Api.Auth;
using Rpg.Api.Data;
using Rpg.Api.Hubs;
using Rpg.Api.Modules.AdminOps;
using Rpg.Api.Modules.Core;
using Rpg.Api.Modules.Kernel;
using Rpg.Api.Modules.LiveEvents;
using Rpg.Api.Modules.WorldRuntime;
using Rpg.Api.Services;
using Rpg.Application.Modules;
using Rpg.Content;

var builder = WebApplication.CreateBuilder(args);

// JSON defaults
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Options & JWT validation
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.PostConfigure<JwtOptions>(options =>
{
    if (string.IsNullOrWhiteSpace(options.SigningKey) || options.SigningKey.Length < 32)
    {
        if (builder.Environment.IsDevelopment())
        {
            options.SigningKey = "dev-only-ashwalker-secret-signing-key-change-in-production-2026!";
        }
        else
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 characters.");
        }
    }
});

// EF Core database (SQLite default with per-connection WAL/busy_timeout pragma interceptor; swap provider here for PostgreSQL)
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=rpg_server.db";
builder.Services.AddSingleton<SqlitePragmaInterceptor>();
builder.Services.AddDbContextFactory<RpgDbContext>((sp, options) =>
{
    options.UseSqlite(connectionString)
        .AddInterceptors(sp.GetRequiredService<SqlitePragmaInterceptor>());
});
builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<RpgDbContext>>().CreateDbContext());

// Game Content Registry (singleton loaded from authoritative `data/` JSON, validated & frozen immutable)
builder.Services.AddSingleton(_ => ContentCatalogLoader.LoadRuntimeCatalog(builder.Configuration["Content:DataPath"], validate: true, freeze: true));

// Universe Architecture (UA) Kernel EventBus & Module Registry
string[] disabledModules = builder.Configuration.GetSection("Modules:Disabled").Get<string[]>() ?? [];
var moduleRegistry = new RpgApiModuleRegistry(
[
    new IdentityModule(),
    new CharactersModule(),
    new WorldRuntimeModule(),
    new PartyModule(),
    new EconomyModule(),
    new LiveEventsModule(),
    new AdminOpsModule()
], disabledModules);
builder.Services.AddSingleton<IModuleEventBus, InProcessModuleEventBus>();
builder.Services.AddSingleton(moduleRegistry);
moduleRegistry.RegisterAll(builder.Services, builder.Configuration);

// Authentication & Authorization
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtAccessor) =>
    {
        var jwt = jwtAccessor.Value;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/game"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// SignalR with UA rate-limit & coordinate validation filter
builder.Services.AddSignalR(o => o.AddFilter<GameHubGuardFilter>())
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// RFC 7807 ProblemDetails & Rate Limiting
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("api", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// CORS (configured origins always allowed; localhost & RFC1918 LAN only in Development)
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5174", "http://127.0.0.1:5174"];
bool isDevEnv = builder.Environment.IsDevelopment();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.SetIsOriginAllowed(origin => IsAllowedOrigin(origin, allowedOrigins, isDevEnv))
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// OpenAPI / Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Ashwalker Online RPG API", Version = "v1" });
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter JWT Bearer token",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { { scheme, Array.Empty<string>() } });
});

var app = builder.Build();

// Wire PartyCombatCoordinator delegates onto GameInstanceManager (avoiding DI circular constructor dependency)
{
    var instMgr = app.Services.GetRequiredService<GameInstanceManager>();
    var partyCoord = app.Services.GetRequiredService<PartyCombatCoordinator>();
    instMgr.PartyMonstersProvider = partyCoord.GetSharedMonstersForMember;
    instMgr.OnLeaderMonstersPublished = partyCoord.PublishLeaderMonsters;
    instMgr.OnMemberVitalsUpdated = partyCoord.UpdateMemberVitals;
}

// Ensure SQLite schema + WAL mode
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RpgDbContext>();
    await db.EnsureDatabaseReadyAsync();
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// Serve shared PNG/WAV assets from repo root `/assets`
string? assetsRoot = ResolveAssetsDirectory(builder.Configuration["AssetsPath"], app.Environment.ContentRootPath);
if (!string.IsNullOrEmpty(assetsRoot) && Directory.Exists(assetsRoot))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(assetsRoot),
        RequestPath = "/assets"
    });
}

app.MapGet("/health", (GameInstanceManager manager, RpgApiModuleRegistry registry) => Results.Ok(new
{
    status = "ok",
    activeInstances = manager.ActiveInstanceCount,
    modules = registry.OrderedModules.Select(m => m.ModuleId)
})).WithTags("Health");

moduleRegistry.MapAll(app);

app.Run();

static string? ResolveAssetsDirectory(string? configured, string contentRoot)
{
    if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
        return Path.GetFullPath(configured);

    foreach (string start in new[] { contentRoot, AppContext.BaseDirectory })
    {
        var dir = new DirectoryInfo(start);
        for (int i = 0; i < 6 && dir != null; i++)
        {
            string candidate = Path.Combine(dir.FullName, "assets");
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
    }
    return null;
}

static bool IsAllowedOrigin(string origin, string[] configuredOrigins, bool allowDevWildcards)
{
    if (string.IsNullOrWhiteSpace(origin)) return false;
    if (configuredOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) return true;
    if (!allowDevWildcards) return false;
    if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
    if (uri.Scheme is not ("http" or "https")) return false;
    if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1")
        return true;

    if (System.Net.IPAddress.TryParse(uri.Host, out var ip) &&
        ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
    {
        var b = ip.GetAddressBytes();
        return b[0] == 10
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            || (b[0] == 192 && b[1] == 168);
    }
    return false;
}

public partial class Program;
