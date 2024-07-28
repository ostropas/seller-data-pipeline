using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Wb
{
    /// <inheritdoc />
    public partial class AddStoreIdToWb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_stocks",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_sales",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_reports",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_orders",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_nm_cards",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_mp_stat_prices",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "store_id",
                table: "wb_campaigns",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_stocks");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_sales");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_reports");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_orders");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_nm_cards");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_mp_stat_prices");

            migrationBuilder.DropColumn(
                name: "store_id",
                table: "wb_campaigns");
        }
    }
}
