using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MojaSpavalica.Migrations
{
    /// <inheritdoc />
    public partial class AddGuideIsPopular : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                name: "IsPopular",
                table: "Guides");
        }
    }
}
