using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations.ConfigDb
{
    /// <inheritdoc />
    public partial class AddBotLiveSlotAndFloor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_bot_user_settings_TradingBotId_UserId_Symbol",
                schema: "config",
                table: "bot_user_settings");

            migrationBuilder.DropIndex(
                name: "IX_bot_statuses_TradingBotId_UserId_Symbol",
                schema: "config",
                table: "bot_statuses");

            migrationBuilder.AddColumn<bool>(
                name: "IsLive",
                schema: "config",
                table: "bot_user_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "MinBalance",
                schema: "config",
                table: "bot_user_settings",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsLive",
                schema: "config",
                table: "bot_statuses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_bot_user_settings_TradingBotId_UserId_Symbol_IsLive",
                schema: "config",
                table: "bot_user_settings",
                columns: new[] { "TradingBotId", "UserId", "Symbol", "IsLive" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bot_statuses_TradingBotId_UserId_Symbol_IsLive",
                schema: "config",
                table: "bot_statuses",
                columns: new[] { "TradingBotId", "UserId", "Symbol", "IsLive" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_bot_user_settings_TradingBotId_UserId_Symbol_IsLive",
                schema: "config",
                table: "bot_user_settings");

            migrationBuilder.DropIndex(
                name: "IX_bot_statuses_TradingBotId_UserId_Symbol_IsLive",
                schema: "config",
                table: "bot_statuses");

            migrationBuilder.DropColumn(
                name: "IsLive",
                schema: "config",
                table: "bot_user_settings");

            migrationBuilder.DropColumn(
                name: "MinBalance",
                schema: "config",
                table: "bot_user_settings");

            migrationBuilder.DropColumn(
                name: "IsLive",
                schema: "config",
                table: "bot_statuses");

            migrationBuilder.CreateIndex(
                name: "IX_bot_user_settings_TradingBotId_UserId_Symbol",
                schema: "config",
                table: "bot_user_settings",
                columns: new[] { "TradingBotId", "UserId", "Symbol" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bot_statuses_TradingBotId_UserId_Symbol",
                schema: "config",
                table: "bot_statuses",
                columns: new[] { "TradingBotId", "UserId", "Symbol" },
                unique: true);
        }
    }
}
