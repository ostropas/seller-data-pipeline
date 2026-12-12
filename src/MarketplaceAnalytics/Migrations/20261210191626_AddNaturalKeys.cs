using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations
{
    /// <inheritdoc />
    public partial class AddNaturalKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "ozon_stocks",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "ozon_daily_delivery_items",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Rows from earlier runs get the UTC day they were loaded on; new rows always carry one.
            migrationBuilder.Sql("UPDATE ozon_stocks SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE ozon_stocks ALTER COLUMN snapshot_date DROP DEFAULT");
            migrationBuilder.Sql("UPDATE ozon_daily_delivery_items SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE ozon_daily_delivery_items ALTER COLUMN snapshot_date DROP DEFAULT");

            // Earlier runs appended the same rows again: keep the latest copy of each key, with its child rows.
            migrationBuilder.Sql("""
                DELETE FROM ozon_supply_orders a USING ozon_supply_orders b
                WHERE a.store_id = b.store_id AND a.supply_order_id = b.supply_order_id AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM ozon_stocks a USING ozon_stocks b
                WHERE a.store_id = b.store_id AND a.sku = b.sku AND a.warehouse_name = b.warehouse_name AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM ozon_posting_main a USING ozon_posting_main b
                WHERE a.store_id = b.store_id AND a.posting_id = b.posting_id AND a.ozon_id = b.ozon_id AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM ozon_delivery_items a USING ozon_delivery_items b
                WHERE a.store_id = b.store_id AND a.posting_number = b.posting_number AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM ozon_daily_delivery_items a USING ozon_daily_delivery_items b
                WHERE a.store_id = b.store_id AND a.posting_number = b.posting_number AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM ozon_analytics a USING ozon_analytics b
                WHERE a.store_id = b.store_id AND a.ozon_id = b.ozon_id AND a.ozon_date = b.ozon_date AND a.id < b.id
                """);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_supply_orders_store_id_supply_order_id",
                table: "ozon_supply_orders",
                columns: new[] { "store_id", "supply_order_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_stocks_store_id_sku_warehouse_name_snapshot_date",
                table: "ozon_stocks",
                columns: new[] { "store_id", "sku", "warehouse_name", "snapshot_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_posting_main_store_id_posting_id_ozon_id",
                table: "ozon_posting_main",
                columns: new[] { "store_id", "posting_id", "ozon_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_delivery_items_store_id_posting_number",
                table: "ozon_delivery_items",
                columns: new[] { "store_id", "posting_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_daily_delivery_items_store_id_posting_number_snapshot_",
                table: "ozon_daily_delivery_items",
                columns: new[] { "store_id", "posting_number", "snapshot_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_analytics_store_id_ozon_id_ozon_date",
                table: "ozon_analytics",
                columns: new[] { "store_id", "ozon_id", "ozon_date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ozon_supply_orders_store_id_supply_order_id",
                table: "ozon_supply_orders");

            migrationBuilder.DropIndex(
                name: "ix_ozon_stocks_store_id_sku_warehouse_name_snapshot_date",
                table: "ozon_stocks");

            migrationBuilder.DropIndex(
                name: "ix_ozon_posting_main_store_id_posting_id_ozon_id",
                table: "ozon_posting_main");

            migrationBuilder.DropIndex(
                name: "ix_ozon_delivery_items_store_id_posting_number",
                table: "ozon_delivery_items");

            migrationBuilder.DropIndex(
                name: "ix_ozon_daily_delivery_items_store_id_posting_number_snapshot_",
                table: "ozon_daily_delivery_items");

            migrationBuilder.DropIndex(
                name: "ix_ozon_analytics_store_id_ozon_id_ozon_date",
                table: "ozon_analytics");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "ozon_stocks");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "ozon_daily_delivery_items");
        }
    }
}
