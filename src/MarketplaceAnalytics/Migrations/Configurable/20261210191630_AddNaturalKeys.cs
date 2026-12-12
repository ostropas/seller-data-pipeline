using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Configurable
{
    /// <inheritdoc />
    public partial class AddNaturalKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "wb_stocks",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "ozon_stocks",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Rows from earlier runs get the UTC day they were loaded on; new rows always carry one.
            migrationBuilder.Sql("UPDATE wb_stocks SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE wb_stocks ALTER COLUMN snapshot_date DROP DEFAULT");
            migrationBuilder.Sql("UPDATE ozon_stocks SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE ozon_stocks ALTER COLUMN snapshot_date DROP DEFAULT");

            // Earlier runs appended the same rows again: keep the latest copy of each key, with its child rows.
            migrationBuilder.Sql("""
                DELETE FROM wb_stocks a USING wb_stocks b
                WHERE a.store_id = b.store_id AND a.barcode = b.barcode AND a.warehouse_name = b.warehouse_name AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM ozon_stocks a USING ozon_stocks b
                WHERE a.store_id = b.store_id AND a.sku = b.sku AND a.warehouse_name = b.warehouse_name AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);

            migrationBuilder.CreateIndex(
                name: "ix_wb_stocks_store_id_barcode_warehouse_name_snapshot_date",
                table: "wb_stocks",
                columns: new[] { "store_id", "barcode", "warehouse_name", "snapshot_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_stocks_store_id_sku_warehouse_name_snapshot_date",
                table: "ozon_stocks",
                columns: new[] { "store_id", "sku", "warehouse_name", "snapshot_date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_wb_stocks_store_id_barcode_warehouse_name_snapshot_date",
                table: "wb_stocks");

            migrationBuilder.DropIndex(
                name: "ix_ozon_stocks_store_id_sku_warehouse_name_snapshot_date",
                table: "ozon_stocks");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "wb_stocks");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "ozon_stocks");
        }
    }
}
