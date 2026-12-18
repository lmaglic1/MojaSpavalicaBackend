using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MojaSpavalica.Migrations
{
    /// <inheritdoc />
    public partial class MonriPurchase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MonriMode",
                table: "Orders",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MonriTransactionId",
                table: "Orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_MonriMode_MonriTransactionId",
                table: "Orders",
                columns: new[] { "MonriMode", "MonriTransactionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_MonriMode_MonriTransactionId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "MonriMode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "MonriTransactionId",
                table: "Orders");
        }
    }
}
