using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Configurable
{
    /// <inheritdoc />
    public partial class ConfigurationGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "group_name",
                table: "wb_tokens",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "group_name",
                table: "ozon_tokens",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_group",
                table: "ozon_stocks",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "group_name",
                table: "wb_tokens");

            migrationBuilder.DropColumn(
                name: "group_name",
                table: "ozon_tokens");

            migrationBuilder.DropColumn(
                name: "store_group",
                table: "ozon_stocks");
        }
    }
}
