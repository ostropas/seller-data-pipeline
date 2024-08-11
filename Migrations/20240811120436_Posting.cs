using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MarketplaceAnalytics.Migrations
{
    /// <inheritdoc />
    public partial class Posting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ozon_posting_main",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<string>(type: "text", nullable: false),
                    posting_id = table.Column<string>(type: "text", nullable: false),
                    start_processing_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    shipment_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    delivery_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    delivery_start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sum = table.Column<float>(type: "real", nullable: false),
                    send_currency = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    ozon_id = table.Column<long>(type: "bigint", nullable: false),
                    article = table.Column<string>(type: "text", nullable: false),
                    final_sum = table.Column<float>(type: "real", nullable: false),
                    item_currency = table.Column<string>(type: "text", nullable: false),
                    customer_price = table.Column<float>(type: "real", nullable: false),
                    customer_currency = table.Column<string>(type: "text", nullable: false),
                    count = table.Column<int>(type: "integer", nullable: false),
                    delivery_price = table.Column<string>(type: "text", nullable: false),
                    related_deliveries = table.Column<string>(type: "text", nullable: false),
                    repurchase = table.Column<string>(type: "text", nullable: false),
                    price_before_sales = table.Column<float>(type: "real", nullable: false),
                    sale_percent = table.Column<string>(type: "text", nullable: false),
                    sale_in_currency = table.Column<float>(type: "real", nullable: false),
                    sale_name = table.Column<string>(type: "text", nullable: false),
                    weight = table.Column<float>(type: "real", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    store_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_posting_main", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ozon_posting_main");
        }
    }
}
