using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "ozon_supply_orders",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "ozon_stocks",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "ozon_delivery_items",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "ozon_daily_delivery_items",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "ozon_analytics",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "store_id",
                table: "ozon_supply_orders");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "ozon_stocks");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "ozon_delivery_items");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "ozon_daily_delivery_items");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "ozon_analytics");
        }
    }
}
