using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations
{
    /// <inheritdoc />
    public partial class UpdateFinancialData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cluster_from",
                table: "ozon_delivery_financial_data",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cluster_to",
                table: "ozon_delivery_financial_data",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cluster_from",
                table: "ozon_daily_delivery_financial_data",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cluster_to",
                table: "ozon_daily_delivery_financial_data",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cluster_from",
                table: "ozon_delivery_financial_data");

            migrationBuilder.DropColumn(
                name: "cluster_to",
                table: "ozon_delivery_financial_data");

            migrationBuilder.DropColumn(
                name: "cluster_from",
                table: "ozon_daily_delivery_financial_data");

            migrationBuilder.DropColumn(
                name: "cluster_to",
                table: "ozon_daily_delivery_financial_data");
        }
    }
}
