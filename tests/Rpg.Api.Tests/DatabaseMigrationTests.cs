using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Rpg.Api.Data;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class DatabaseMigrationTests : IDisposable
{
    private readonly List<string> _tempFiles = [];

    private string NewTempDbPath()
    {
        string path = Path.Combine(Path.GetTempPath(), $"rpg_mig_test_{Guid.NewGuid():N}.db");
        _tempFiles.Add(path);
        return path;
    }

    private static RpgDbContext CreateSqliteContext(string dbPath)
    {
        var builder = new DbContextOptionsBuilder<RpgDbContext>();
        builder.UseSqlite($"Data Source={dbPath}")
            .AddInterceptors(new SqlitePragmaInterceptor());
        return new RpgDbContext(builder.Options);
    }

    [Fact]
    public async Task FreshDatabase_AppliesMigrations_EnforcesForeignKeys_AndOrdersUtcDateTimesInSql()
    {
        string dbPath = NewTempDbPath();
        await using var db = CreateSqliteContext(dbPath);
        await db.EnsureDatabaseReadyAsync();

        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        Assert.NotEmpty(applied);
        Assert.Contains(applied, m => m.EndsWith("_InitialSchema", StringComparison.Ordinal));

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        Assert.Empty(pending);

        // Foreign keys must reject orphan stash rows
        db.AccountStashItems.Add(new AccountStashItemEntity
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            BaseItemId = "BASE001",
            DisplayName = "Orphan Relic",
            Slot = "MainHand",
            Rarity = "Common",
            ItemLevel = 1,
            SavedItemJson = "{}",
            StoredAtUtc = DateTime.UtcNow
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Round-trip UTC DateTime and verify SQL ORDER BY DESC works directly on SQLite
        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            Username = "miguser",
            NormalizedUsername = "MIGUSER",
            Email = "mig@example.com",
            NormalizedEmail = "MIG@EXAMPLE.COM",
            PasswordHash = "hash",
            Role = "Player",
            CreatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.Users.Add(user);

        var t1 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        db.EconomyAuditLogs.AddRange(
            new EconomyAuditLogEntity { Id = Guid.NewGuid(), ActionType = "TestOld", ActorUserId = user.Id, ItemDisplayName = "Old", CreatedAtUtc = t1 },
            new EconomyAuditLogEntity { Id = Guid.NewGuid(), ActionType = "TestNew", ActorUserId = user.Id, ItemDisplayName = "New", CreatedAtUtc = t2 });
        await db.SaveChangesAsync();

        var ordered = await db.EconomyAuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.ActionType, x.CreatedAtUtc })
            .ToListAsync();

        Assert.Equal("TestNew", ordered[0].ActionType);
        Assert.Equal(DateTimeKind.Utc, ordered[0].CreatedAtUtc.Kind);
        Assert.Equal(t2, ordered[0].CreatedAtUtc);
        Assert.Equal("TestOld", ordered[1].ActionType);
    }

    [Fact]
    public async Task LegacyPreMigrationSqliteDatabase_BaselinesAndMigratesCleanly()
    {
        string dbPath = NewTempDbPath();

        // Simulate an older EnsureCreated SQLite DB missing __EFMigrationsHistory and additive columns/tables
        await using (var conn = new SqliteConnection($"Data Source={dbPath}"))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE users (
                    Id TEXT NOT NULL PRIMARY KEY,
                    Username TEXT NOT NULL,
                    NormalizedUsername TEXT NOT NULL,
                    Email TEXT NOT NULL,
                    NormalizedEmail TEXT NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    Role TEXT NOT NULL,
                    CreatedAtUtc TEXT NOT NULL
                );
                CREATE UNIQUE INDEX IX_users_NormalizedUsername ON users (NormalizedUsername);
                CREATE UNIQUE INDEX IX_users_NormalizedEmail ON users (NormalizedEmail);
                CREATE TABLE refresh_tokens (
                    Id TEXT NOT NULL PRIMARY KEY,
                    UserId TEXT NOT NULL REFERENCES users(Id) ON DELETE CASCADE,
                    TokenHash TEXT NOT NULL,
                    ExpiresAtUtc TEXT NOT NULL,
                    RevokedAtUtc TEXT NULL,
                    CreatedAtUtc TEXT NOT NULL
                );
                CREATE UNIQUE INDEX IX_refresh_tokens_TokenHash ON refresh_tokens (TokenHash);
                CREATE TABLE characters (
                    Id TEXT NOT NULL PRIMARY KEY,
                    UserId TEXT NOT NULL REFERENCES users(Id) ON DELETE CASCADE,
                    Name TEXT NOT NULL,
                    NormalizedName TEXT NOT NULL,
                    Archetype TEXT NOT NULL,
                    Level INTEGER NOT NULL,
                    CurrentAreaId TEXT NOT NULL,
                    SavePayloadJson TEXT NOT NULL,
                    RowVersion INTEGER NOT NULL,
                    PlaytimeSeconds REAL NOT NULL,
                    CreatedAtUtc TEXT NOT NULL,
                    UpdatedAtUtc TEXT NOT NULL
                );
                CREATE UNIQUE INDEX IX_characters_UserId_NormalizedName ON characters (UserId, NormalizedName);
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        await using var db = CreateSqliteContext(dbPath);
        await db.EnsureDatabaseReadyAsync();

        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        Assert.Contains(applied, m => m.EndsWith("_InitialSchema", StringComparison.Ordinal));
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        // Additive columns & tables must be queryable without errors
        Assert.Equal(0, await db.Characters.CountAsync(c => c.LastChannelId == "ch-01"));
        Assert.Equal(0, await db.AccountStashItems.CountAsync());
        Assert.Equal(0, await db.MarketListings.CountAsync());
        Assert.Equal(0, await db.PendingCurrencyPayouts.CountAsync());
        Assert.Equal(0, await db.EconomyAuditLogs.CountAsync());
        Assert.Equal(0, await db.LiveEvents.CountAsync());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (string path in _tempFiles)
        {
            foreach (string suffix in new[] { "", "-wal", "-shm" })
            {
                try { if (File.Exists(path + suffix)) File.Delete(path + suffix); } catch { }
            }
        }
    }
}
