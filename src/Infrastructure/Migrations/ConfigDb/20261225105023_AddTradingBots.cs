using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations.ConfigDb
{
    /// <inheritdoc />
    public partial class AddTradingBots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bot_api_keys",
                schema: "config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    KeyHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreateDate = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "now() at time zone 'utc'"),
                    RevokedAt = table.Column<DateTime>(type: "timestamp", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_api_keys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "trading_bots",
                schema: "config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Parameters = table.Column<string>(type: "jsonb", nullable: false),
                    PersonalParameters = table.Column<string>(type: "jsonb", nullable: false),
                    CreateDate = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "now() at time zone 'utc'")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trading_bots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bot_statuses",
                schema: "config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TradingBotId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    Detail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsLiveAccount = table.Column<bool>(type: "boolean", nullable: true),
                    Balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    AppliedVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ReportedAt = table.Column<DateTime>(type: "timestamp", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_statuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bot_statuses_trading_bots_TradingBotId",
                        column: x => x.TradingBotId,
                        principalSchema: "config",
                        principalTable: "trading_bots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bot_strategy_settings",
                schema: "config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TradingBotId = table.Column<int>(type: "integer", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Values = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_strategy_settings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bot_strategy_settings_trading_bots_TradingBotId",
                        column: x => x.TradingBotId,
                        principalSchema: "config",
                        principalTable: "trading_bots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bot_user_settings",
                schema: "config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TradingBotId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccountNumber = table.Column<long>(type: "bigint", nullable: true),
                    Values = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_user_settings", x => x.Id);
                    table.CheckConstraint("CK_bot_user_settings_account", "NOT \"IsEnabled\" OR \"AccountNumber\" IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_bot_user_settings_trading_bots_TradingBotId",
                        column: x => x.TradingBotId,
                        principalSchema: "config",
                        principalTable: "trading_bots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bot_api_keys_KeyHash",
                schema: "config",
                table: "bot_api_keys",
                column: "KeyHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bot_statuses_TradingBotId_UserId_Symbol",
                schema: "config",
                table: "bot_statuses",
                columns: new[] { "TradingBotId", "UserId", "Symbol" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bot_strategy_settings_TradingBotId_Symbol",
                schema: "config",
                table: "bot_strategy_settings",
                columns: new[] { "TradingBotId", "Symbol" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bot_user_settings_TradingBotId_UserId_Symbol",
                schema: "config",
                table: "bot_user_settings",
                columns: new[] { "TradingBotId", "UserId", "Symbol" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trading_bots_Name",
                schema: "config",
                table: "trading_bots",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bot_api_keys",
                schema: "config");

            migrationBuilder.DropTable(
                name: "bot_statuses",
                schema: "config");

            migrationBuilder.DropTable(
                name: "bot_strategy_settings",
                schema: "config");

            migrationBuilder.DropTable(
                name: "bot_user_settings",
                schema: "config");

            migrationBuilder.DropTable(
                name: "trading_bots",
                schema: "config");
        }
    }
}
