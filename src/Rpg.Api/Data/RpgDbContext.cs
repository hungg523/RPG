using Microsoft.EntityFrameworkCore;

namespace Rpg.Api.Data;

public sealed class RpgDbContext : DbContext
{
    public RpgDbContext(DbContextOptions<RpgDbContext> options) : base(options) { }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    public DbSet<CharacterEntity> Characters => Set<CharacterEntity>();
    public DbSet<AccountStashItemEntity> AccountStashItems => Set<AccountStashItemEntity>();
    public DbSet<MarketListingEntity> MarketListings => Set<MarketListingEntity>();
    public DbSet<PendingCurrencyPayoutEntity> PendingCurrencyPayouts => Set<PendingCurrencyPayoutEntity>();
    public DbSet<EconomyAuditLogEntity> EconomyAuditLogs => Set<EconomyAuditLogEntity>();
    public DbSet<LiveEventEntity> LiveEvents => Set<LiveEventEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>(e =>
        {
            e.ToTable("users");
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.NormalizedUsername).IsUnique();
            e.HasIndex(u => u.NormalizedEmail).IsUnique();
            e.Property(u => u.Username).IsRequired();
            e.Property(u => u.Email).IsRequired();
            e.Property(u => u.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<RefreshTokenEntity>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasOne(t => t.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CharacterEntity>(e =>
        {
            e.ToTable("characters");
            e.HasKey(c => c.Id);
            e.HasIndex(c => new { c.UserId, c.NormalizedName }).IsUnique();
            e.Property(c => c.Name).IsRequired();
            e.Property(c => c.SavePayloadJson).IsRequired();
            e.Property(c => c.RowVersion).IsConcurrencyToken();
            e.HasOne(c => c.User)
                .WithMany(u => u.Characters)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccountStashItemEntity>(e =>
        {
            e.ToTable("account_stash_items");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.UserId);
        });

        modelBuilder.Entity<MarketListingEntity>(e =>
        {
            e.ToTable("market_listings");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Status, x.Rarity });
            e.HasIndex(x => x.SellerUserId);
        });

        modelBuilder.Entity<PendingCurrencyPayoutEntity>(e =>
        {
            e.ToTable("pending_currency_payouts");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.UserId);
        });

        modelBuilder.Entity<EconomyAuditLogEntity>(e =>
        {
            e.ToTable("ec_audit_ledger");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CreatedAtUtc);
            e.HasIndex(x => x.ActorUserId);
            e.HasIndex(x => x.ReferenceId);
        });

        modelBuilder.Entity<LiveEventEntity>(e =>
        {
            e.ToTable("ev_live_events");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.IsActive, x.StartsAtUtc, x.EndsAtUtc });
            e.HasIndex(x => x.Code);
        });
    }

    public async Task EnsureDatabaseReadyAsync(CancellationToken ct = default)
    {
        await Database.EnsureCreatedAsync(ct).ConfigureAwait(false);
        if (Database.IsSqlite())
        {
            await Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;", ct).ConfigureAwait(false);

            // Safe additive schema upgrade for pre-existing local SQLite databases
            var conn = Database.GetDbConnection();
            bool shouldClose = conn.State != System.Data.ConnectionState.Open;
            if (shouldClose) await conn.OpenAsync(ct).ConfigureAwait(false);
            try
            {
                var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(characters);";
                    await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        var colName = reader["name"]?.ToString();
                        if (!string.IsNullOrEmpty(colName)) cols.Add(colName);
                    }
                }
                foreach (var (col, ddl) in new[]
                {
                    ("LastChannelId", "ALTER TABLE characters ADD COLUMN LastChannelId TEXT NOT NULL DEFAULT 'ch-01';"),
                    ("BossKillsCount", "ALTER TABLE characters ADD COLUMN BossKillsCount INTEGER NOT NULL DEFAULT 0;"),
                    ("HighestEndgameTier", "ALTER TABLE characters ADD COLUMN HighestEndgameTier INTEGER NOT NULL DEFAULT 1;")
                })
                {
                    if (cols.Contains(col)) continue;
                    try
                    {
                        await Database.ExecuteSqlRawAsync(ddl, ct).ConfigureAwait(false);
                    }
                    catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase))
                    {
                        // Column already created by EnsureCreatedAsync or concurrent startup
                    }
                }

                await Database.ExecuteSqlRawAsync("""
                    CREATE TABLE IF NOT EXISTS account_stash_items (
                        Id TEXT NOT NULL PRIMARY KEY,
                        UserId TEXT NOT NULL,
                        BaseItemId TEXT NOT NULL,
                        UniqueId TEXT NULL,
                        DisplayName TEXT NOT NULL,
                        Slot TEXT NOT NULL,
                        Rarity TEXT NOT NULL,
                        ItemLevel INTEGER NOT NULL,
                        SavedItemJson TEXT NOT NULL,
                        StoredAtUtc TEXT NOT NULL
                    );
                    CREATE INDEX IF NOT EXISTS IX_account_stash_items_UserId ON account_stash_items (UserId);

                    CREATE TABLE IF NOT EXISTS market_listings (
                        Id TEXT NOT NULL PRIMARY KEY,
                        SellerUserId TEXT NOT NULL,
                        SellerCharacterName TEXT NOT NULL,
                        BaseItemId TEXT NOT NULL,
                        UniqueId TEXT NULL,
                        DisplayName TEXT NOT NULL,
                        Slot TEXT NOT NULL,
                        Rarity TEXT NOT NULL,
                        ItemLevel INTEGER NOT NULL,
                        SavedItemJson TEXT NOT NULL,
                        PriceOrbType TEXT NOT NULL,
                        PriceAmount INTEGER NOT NULL,
                        Status TEXT NOT NULL,
                        BuyerUserId TEXT NULL,
                        CreatedAtUtc TEXT NOT NULL,
                        SoldAtUtc TEXT NULL
                    );
                    CREATE INDEX IF NOT EXISTS IX_market_listings_Status_Rarity ON market_listings (Status, Rarity);
                    CREATE INDEX IF NOT EXISTS IX_market_listings_SellerUserId ON market_listings (SellerUserId);

                    CREATE TABLE IF NOT EXISTS pending_currency_payouts (
                        Id TEXT NOT NULL PRIMARY KEY,
                        UserId TEXT NOT NULL,
                        OrbType TEXT NOT NULL,
                        Amount INTEGER NOT NULL,
                        SourceDescription TEXT NOT NULL,
                        ClaimedAtUtc TEXT NULL,
                        CreatedAtUtc TEXT NOT NULL
                    );
                    CREATE INDEX IF NOT EXISTS IX_pending_currency_payouts_UserId ON pending_currency_payouts (UserId);

                    CREATE TABLE IF NOT EXISTS ec_audit_ledger (
                        Id TEXT NOT NULL PRIMARY KEY,
                        ActionType TEXT NOT NULL,
                        ActorUserId TEXT NOT NULL,
                        CounterpartyUserId TEXT NULL,
                        CharacterId TEXT NULL,
                        ItemInstanceId TEXT NULL,
                        ItemDisplayName TEXT NOT NULL,
                        OrbType TEXT NULL,
                        OrbDelta INTEGER NOT NULL,
                        ReferenceId TEXT NULL,
                        CreatedAtUtc TEXT NOT NULL
                    );
                    CREATE INDEX IF NOT EXISTS IX_ec_audit_ledger_CreatedAtUtc ON ec_audit_ledger (CreatedAtUtc);
                    CREATE INDEX IF NOT EXISTS IX_ec_audit_ledger_ActorUserId ON ec_audit_ledger (ActorUserId);
                    CREATE INDEX IF NOT EXISTS IX_ec_audit_ledger_ReferenceId ON ec_audit_ledger (ReferenceId);

                    CREATE TABLE IF NOT EXISTS ev_live_events (
                        Id TEXT NOT NULL PRIMARY KEY,
                        Code TEXT NOT NULL,
                        Title TEXT NOT NULL,
                        Description TEXT NOT NULL,
                        EventType TEXT NOT NULL,
                        ModifierValue REAL NOT NULL,
                        IsActive INTEGER NOT NULL,
                        StartsAtUtc TEXT NOT NULL,
                        EndsAtUtc TEXT NOT NULL,
                        CreatedAtUtc TEXT NOT NULL,
                        CreatedByUserId TEXT NOT NULL
                    );
                    CREATE INDEX IF NOT EXISTS IX_ev_live_events_Active_Window ON ev_live_events (IsActive, StartsAtUtc, EndsAtUtc);
                    CREATE INDEX IF NOT EXISTS IX_ev_live_events_Code ON ev_live_events (Code);
                    """, ct).ConfigureAwait(false);
            }
            finally
            {
                if (shouldClose) await conn.CloseAsync().ConfigureAwait(false);
            }
        }
    }
}
