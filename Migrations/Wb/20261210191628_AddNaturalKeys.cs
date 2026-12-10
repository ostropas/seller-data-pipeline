using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Wb
{
    /// <inheritdoc />
    public partial class AddNaturalKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_period_comparison_period_comparison",
                table: "wb_nm_conversions");

            migrationBuilder.DropForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_previous_period_previous_period",
                table: "wb_nm_conversions");

            migrationBuilder.DropForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_selected_period_selected_period",
                table: "wb_nm_conversions");

            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "wb_stocks",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "wb_nm_cards",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "wb_mp_stat_prices",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "snapshot_date",
                table: "wb_campaigns",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Re-created before the cleanup below, so deleting a card also deletes its conversions.
            migrationBuilder.AddForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_period_comparison_period_comparison",
                table: "wb_nm_conversions",
                column: "period_comparison",
                principalTable: "wb_nm_period_comparison",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_previous_period_previous_period",
                table: "wb_nm_conversions",
                column: "previous_period",
                principalTable: "wb_nm_previous_period",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_selected_period_selected_period",
                table: "wb_nm_conversions",
                column: "selected_period",
                principalTable: "wb_nm_selected_period",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            // Rows from earlier runs get the UTC day they were loaded on; new rows always carry one.
            migrationBuilder.Sql("UPDATE wb_stocks SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE wb_stocks ALTER COLUMN snapshot_date DROP DEFAULT");
            // Cards loaded before update_time existed have 0001-01-01 in it; the end of the report period is their day.
            // Without a readable one a card keeps the column default for now and is numbered below.
            migrationBuilder.Sql("""
                UPDATE wb_nm_cards c SET snapshot_date = CASE
                    WHEN c.update_time >= '2000-01-01' THEN (c.update_time AT TIME ZONE 'UTC')::date
                    ELSE COALESCE(
                        (SELECT left(p."end", 10)::date
                         FROM wb_nm_statistics s JOIN wb_nm_selected_period p ON p.statistics_id = s.id
                         WHERE s.card_id = c.id AND left(p."end", 10) ~ '^[0-9]{4}-[0-9]{2}-[0-9]{2}$'
                         LIMIT 1),
                        DATE '0001-01-01')
                END
                """);
            // Each copy of such a card gets its own day before 2000, which no real snapshot has; numbered per card,
            // so the offset stays far from the lowest date PostgreSQL can store.
            migrationBuilder.Sql("""
                UPDATE wb_nm_cards c SET snapshot_date = DATE '1999-12-31' - n.copy::int
                FROM (SELECT id, row_number() OVER (PARTITION BY store_id, nm_id ORDER BY id) AS copy
                      FROM wb_nm_cards WHERE snapshot_date = DATE '0001-01-01') n
                WHERE c.id = n.id
                """);
            migrationBuilder.Sql("ALTER TABLE wb_nm_cards ALTER COLUMN snapshot_date DROP DEFAULT");
            migrationBuilder.Sql("UPDATE wb_mp_stat_prices SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE wb_mp_stat_prices ALTER COLUMN snapshot_date DROP DEFAULT");
            migrationBuilder.Sql("UPDATE wb_campaigns SET snapshot_date = (update_time AT TIME ZONE 'UTC')::date");
            migrationBuilder.Sql("ALTER TABLE wb_campaigns ALTER COLUMN snapshot_date DROP DEFAULT");

            // An empty srid is no order id; as NULL it stays out of the unique key, like a missing one.
            migrationBuilder.Sql("UPDATE wb_orders SET srid = NULL WHERE srid = ''");

            // Earlier runs appended the same rows again: keep the latest copy of each key, with its child rows.
            migrationBuilder.Sql("""
                DELETE FROM wb_stocks a USING wb_stocks b
                WHERE a.store_id = b.store_id AND a.barcode = b.barcode AND a.warehouse_name = b.warehouse_name AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM wb_sales a USING wb_sales b
                WHERE a.store_id = b.store_id AND a.sale_id = b.sale_id AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM wb_reports a USING wb_reports b
                WHERE a.store_id = b.store_id AND a.rrd_id = b.rrd_id AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM wb_orders a USING wb_orders b
                WHERE a.store_id = b.store_id AND a.srid = b.srid AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM wb_nm_cards a USING wb_nm_cards b
                WHERE a.store_id = b.store_id AND a.nm_id = b.nm_id AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);
            migrationBuilder.Sql("""
                DELETE FROM wb_mp_stat_prices a USING wb_mp_stat_prices b
                WHERE a.store_id = b.store_id AND a.seller = b.seller AND a.id = b.id AND a.snapshot_date = b.snapshot_date AND a.internal_id < b.internal_id
                """);
            migrationBuilder.Sql("""
                DELETE FROM wb_campaigns a USING wb_campaigns b
                WHERE a.store_id = b.store_id AND a.advert_id = b.advert_id AND a.snapshot_date = b.snapshot_date AND a.id < b.id
                """);

            migrationBuilder.CreateIndex(
                name: "ix_wb_stocks_store_id_barcode_warehouse_name_snapshot_date",
                table: "wb_stocks",
                columns: new[] { "store_id", "barcode", "warehouse_name", "snapshot_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_sales_store_id_sale_id",
                table: "wb_sales",
                columns: new[] { "store_id", "sale_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_reports_store_id_rrd_id",
                table: "wb_reports",
                columns: new[] { "store_id", "rrd_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_orders_store_id_srid",
                table: "wb_orders",
                columns: new[] { "store_id", "srid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_cards_store_id_nm_id_snapshot_date",
                table: "wb_nm_cards",
                columns: new[] { "store_id", "nm_id", "snapshot_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_mp_stat_prices_store_id_seller_id_snapshot_date",
                table: "wb_mp_stat_prices",
                columns: new[] { "store_id", "seller", "id", "snapshot_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_campaigns_store_id_advert_id_snapshot_date",
                table: "wb_campaigns",
                columns: new[] { "store_id", "advert_id", "snapshot_date" },
                unique: true);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_period_comparison_period_comparison",
                table: "wb_nm_conversions");

            migrationBuilder.DropForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_previous_period_previous_period",
                table: "wb_nm_conversions");

            migrationBuilder.DropForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_selected_period_selected_period",
                table: "wb_nm_conversions");

            migrationBuilder.DropIndex(
                name: "ix_wb_stocks_store_id_barcode_warehouse_name_snapshot_date",
                table: "wb_stocks");

            migrationBuilder.DropIndex(
                name: "ix_wb_sales_store_id_sale_id",
                table: "wb_sales");

            migrationBuilder.DropIndex(
                name: "ix_wb_reports_store_id_rrd_id",
                table: "wb_reports");

            migrationBuilder.DropIndex(
                name: "ix_wb_orders_store_id_srid",
                table: "wb_orders");

            migrationBuilder.DropIndex(
                name: "ix_wb_nm_cards_store_id_nm_id_snapshot_date",
                table: "wb_nm_cards");

            migrationBuilder.DropIndex(
                name: "ix_wb_mp_stat_prices_store_id_seller_id_snapshot_date",
                table: "wb_mp_stat_prices");

            migrationBuilder.DropIndex(
                name: "ix_wb_campaigns_store_id_advert_id_snapshot_date",
                table: "wb_campaigns");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "wb_stocks");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "wb_nm_cards");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "wb_mp_stat_prices");

            migrationBuilder.DropColumn(
                name: "snapshot_date",
                table: "wb_campaigns");

            migrationBuilder.AddForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_period_comparison_period_comparison",
                table: "wb_nm_conversions",
                column: "period_comparison",
                principalTable: "wb_nm_period_comparison",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_previous_period_previous_period",
                table: "wb_nm_conversions",
                column: "previous_period",
                principalTable: "wb_nm_previous_period",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wb_nm_conversions_wb_nm_selected_period_selected_period",
                table: "wb_nm_conversions",
                column: "selected_period",
                principalTable: "wb_nm_selected_period",
                principalColumn: "id");
        }
    }
}
