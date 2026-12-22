using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rpg.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ec_audit_ledger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ActionType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    ActorUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CounterpartyUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ItemInstanceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ItemDisplayName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    OrbType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    OrbDelta = table.Column<int>(type: "INTEGER", nullable: false),
                    ReferenceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ec_audit_ledger", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ev_live_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 48, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 400, nullable: false),
                    EventType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    ModifierValue = table.Column<float>(type: "REAL", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    StartsAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ev_live_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    NormalizedUsername = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "account_stash_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BaseItemId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    UniqueId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Slot = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Rarity = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    ItemLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    SavedItemJson = table.Column<string>(type: "TEXT", nullable: false),
                    StoredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_stash_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_account_stash_items_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "characters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Archetype = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    Level = table.Column<int>(type: "INTEGER", nullable: false),
                    CurrentAreaId = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    LastChannelId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    BossKillsCount = table.Column<int>(type: "INTEGER", nullable: false),
                    HighestEndgameTier = table.Column<int>(type: "INTEGER", nullable: false),
                    SavePayloadJson = table.Column<string>(type: "TEXT", nullable: false),
                    RowVersion = table.Column<int>(type: "INTEGER", nullable: false),
                    PlaytimeSeconds = table.Column<double>(type: "REAL", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_characters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_characters_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "market_listings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SellerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SellerCharacterName = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    BaseItemId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    UniqueId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Slot = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Rarity = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    ItemLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    SavedItemJson = table.Column<string>(type: "TEXT", nullable: false),
                    PriceOrbType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    PriceAmount = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    BuyerUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SoldAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_listings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_market_listings_users_BuyerUserId",
                        column: x => x.BuyerUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_market_listings_users_SellerUserId",
                        column: x => x.SellerUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pending_currency_payouts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OrbType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Amount = table.Column<int>(type: "INTEGER", nullable: false),
                    SourceDescription = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    ClaimedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pending_currency_payouts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pending_currency_payouts_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TokenHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_stash_items_UserId",
                table: "account_stash_items",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_characters_HighestEndgameTier_Level",
                table: "characters",
                columns: new[] { "HighestEndgameTier", "Level" });

            migrationBuilder.CreateIndex(
                name: "IX_characters_Level_BossKillsCount",
                table: "characters",
                columns: new[] { "Level", "BossKillsCount" });

            migrationBuilder.CreateIndex(
                name: "IX_characters_UserId_NormalizedName",
                table: "characters",
                columns: new[] { "UserId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ec_audit_ledger_ActionType_CreatedAtUtc",
                table: "ec_audit_ledger",
                columns: new[] { "ActionType", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ec_audit_ledger_ActorUserId",
                table: "ec_audit_ledger",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ec_audit_ledger_CreatedAtUtc",
                table: "ec_audit_ledger",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ec_audit_ledger_ReferenceId",
                table: "ec_audit_ledger",
                column: "ReferenceId");

            migrationBuilder.CreateIndex(
                name: "IX_ev_live_events_Code",
                table: "ev_live_events",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_ev_live_events_IsActive_StartsAtUtc_EndsAtUtc",
                table: "ev_live_events",
                columns: new[] { "IsActive", "StartsAtUtc", "EndsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_BuyerUserId",
                table: "market_listings",
                column: "BuyerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_SellerUserId",
                table: "market_listings",
                column: "SellerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_Status_Rarity",
                table: "market_listings",
                columns: new[] { "Status", "Rarity" });

            migrationBuilder.CreateIndex(
                name: "IX_pending_currency_payouts_UserId",
                table: "pending_currency_payouts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_pending_currency_payouts_UserId_ClaimedAtUtc",
                table: "pending_currency_payouts",
                columns: new[] { "UserId", "ClaimedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_ExpiresAtUtc",
                table: "refresh_tokens",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_TokenHash",
                table: "refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId",
                table: "refresh_tokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_users_NormalizedEmail",
                table: "users",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_NormalizedUsername",
                table: "users",
                column: "NormalizedUsername",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_stash_items");

            migrationBuilder.DropTable(
                name: "characters");

            migrationBuilder.DropTable(
                name: "ec_audit_ledger");

            migrationBuilder.DropTable(
                name: "ev_live_events");

            migrationBuilder.DropTable(
                name: "market_listings");

            migrationBuilder.DropTable(
                name: "pending_currency_payouts");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
