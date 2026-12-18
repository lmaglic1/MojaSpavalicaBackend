using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MojaSpavalica.Migrations
{
    /// <inheritdoc />
    public partial class GuidePopularityAndPurchaseEmailRetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AdminNotificationPending",
                table: "Orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PendingDownloadToken",
                table: "Orders",
                type: "character varying(43)",
                maxLength: 43,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPopular",
                table: "Guides",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdminNotificationPending",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PendingDownloadToken",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "IsPopular",
                table: "Guides");
        }
    }
}
