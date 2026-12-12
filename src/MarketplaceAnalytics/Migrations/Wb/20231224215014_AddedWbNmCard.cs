using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Wb
{
    /// <inheritdoc />
    public partial class AddedWbNmCard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wb_nm_cards",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nm_id = table.Column<int>(type: "integer", nullable: false),
                    vendor_code = table.Column<string>(type: "text", nullable: false),
                    brand_name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_cards", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_objects",
                columns: table => new
                {
                    internal_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    card_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_objects", x => x.internal_id);
                    table.ForeignKey(
                        name: "fk_wb_nm_objects_wb_nm_cards_card_id",
                        column: x => x.card_id,
                        principalTable: "wb_nm_cards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_statistics",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    card_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_statistics", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_nm_statistics_wb_nm_cards_card_id",
                        column: x => x.card_id,
                        principalTable: "wb_nm_cards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_stocks",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    stocks_mp = table.Column<int>(type: "integer", nullable: false),
                    stocks_wb = table.Column<int>(type: "integer", nullable: false),
                    card_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_stocks", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_nm_stocks_wb_nm_cards_card_id",
                        column: x => x.card_id,
                        principalTable: "wb_nm_cards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_tags",
                columns: table => new
                {
                    internal_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    card_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_tags", x => x.internal_id);
                    table.ForeignKey(
                        name: "fk_wb_nm_tags_wb_nm_cards_card_id",
                        column: x => x.card_id,
                        principalTable: "wb_nm_cards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_period_comparison",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    open_card_dynamics = table.Column<int>(type: "integer", nullable: false),
                    add_to_cart_dynamics = table.Column<int>(type: "integer", nullable: false),
                    orders_count_dynamics = table.Column<int>(type: "integer", nullable: false),
                    orders_sum_rub_dynamics = table.Column<int>(type: "integer", nullable: false),
                    buyouts_count_dynamics = table.Column<int>(type: "integer", nullable: false),
                    buyouts_sum_rub_dynamics = table.Column<int>(type: "integer", nullable: false),
                    cancel_count_dynamics = table.Column<int>(type: "integer", nullable: false),
                    cancel_sum_rub_dynamics = table.Column<int>(type: "integer", nullable: false),
                    avg_orders_count_per_day_dynamics = table.Column<int>(type: "integer", nullable: false),
                    avg_price_rub_dynamics = table.Column<int>(type: "integer", nullable: false),
                    statistics_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_period_comparison", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_nm_period_comparison_wb_nm_statistics_statistics_id",
                        column: x => x.statistics_id,
                        principalTable: "wb_nm_statistics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_previous_period",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    begin = table.Column<string>(type: "text", nullable: false),
                    end = table.Column<string>(type: "text", nullable: false),
                    open_card_count = table.Column<int>(type: "integer", nullable: false),
                    add_to_cart_count = table.Column<int>(type: "integer", nullable: false),
                    orders_count = table.Column<int>(type: "integer", nullable: false),
                    orders_sum_rub = table.Column<int>(type: "integer", nullable: false),
                    buyouts_count = table.Column<int>(type: "integer", nullable: false),
                    buyouts_sum_rub = table.Column<int>(type: "integer", nullable: false),
                    cancel_count = table.Column<int>(type: "integer", nullable: false),
                    cancel_sum_rub = table.Column<int>(type: "integer", nullable: false),
                    avg_price_rub = table.Column<int>(type: "integer", nullable: false),
                    avg_orders_count_per_day = table.Column<double>(type: "double precision", nullable: false),
                    statistics_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_previous_period", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_nm_previous_period_wb_nm_statistics_statistics_id",
                        column: x => x.statistics_id,
                        principalTable: "wb_nm_statistics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_selected_period",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    begin = table.Column<string>(type: "text", nullable: false),
                    end = table.Column<string>(type: "text", nullable: false),
                    open_card_count = table.Column<int>(type: "integer", nullable: false),
                    add_to_cart_count = table.Column<int>(type: "integer", nullable: false),
                    orders_count = table.Column<int>(type: "integer", nullable: false),
                    orders_sum_rub = table.Column<int>(type: "integer", nullable: false),
                    buyouts_count = table.Column<int>(type: "integer", nullable: false),
                    buyouts_sum_rub = table.Column<int>(type: "integer", nullable: false),
                    cancel_count = table.Column<int>(type: "integer", nullable: false),
                    cancel_sum_rub = table.Column<int>(type: "integer", nullable: false),
                    avg_price_rub = table.Column<int>(type: "integer", nullable: false),
                    avg_orders_count_per_day = table.Column<int>(type: "integer", nullable: false),
                    statistics_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_selected_period", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_nm_selected_period_wb_nm_statistics_statistics_id",
                        column: x => x.statistics_id,
                        principalTable: "wb_nm_statistics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_nm_conversions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    add_to_cart_percent = table.Column<int>(type: "integer", nullable: false),
                    cart_to_order_percent = table.Column<int>(type: "integer", nullable: false),
                    buyouts_percent = table.Column<int>(type: "integer", nullable: false),
                    selected_period = table.Column<long>(type: "bigint", nullable: true),
                    previous_period = table.Column<long>(type: "bigint", nullable: true),
                    period_comparison = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_nm_conversions", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_nm_conversions_wb_nm_period_comparison_period_comparison",
                        column: x => x.period_comparison,
                        principalTable: "wb_nm_period_comparison",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_wb_nm_conversions_wb_nm_previous_period_previous_period",
                        column: x => x.previous_period,
                        principalTable: "wb_nm_previous_period",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_wb_nm_conversions_wb_nm_selected_period_selected_period",
                        column: x => x.selected_period,
                        principalTable: "wb_nm_selected_period",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_conversions_period_comparison",
                table: "wb_nm_conversions",
                column: "period_comparison",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_conversions_previous_period",
                table: "wb_nm_conversions",
                column: "previous_period",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_conversions_selected_period",
                table: "wb_nm_conversions",
                column: "selected_period",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_objects_card_id",
                table: "wb_nm_objects",
                column: "card_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_period_comparison_statistics_id",
                table: "wb_nm_period_comparison",
                column: "statistics_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_previous_period_statistics_id",
                table: "wb_nm_previous_period",
                column: "statistics_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_selected_period_statistics_id",
                table: "wb_nm_selected_period",
                column: "statistics_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_statistics_card_id",
                table: "wb_nm_statistics",
                column: "card_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_stocks_card_id",
                table: "wb_nm_stocks",
                column: "card_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wb_nm_tags_card_id",
                table: "wb_nm_tags",
                column: "card_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wb_nm_conversions");

            migrationBuilder.DropTable(
                name: "wb_nm_objects");

            migrationBuilder.DropTable(
                name: "wb_nm_stocks");

            migrationBuilder.DropTable(
                name: "wb_nm_tags");

            migrationBuilder.DropTable(
                name: "wb_nm_period_comparison");

            migrationBuilder.DropTable(
                name: "wb_nm_previous_period");

            migrationBuilder.DropTable(
                name: "wb_nm_selected_period");

            migrationBuilder.DropTable(
                name: "wb_nm_statistics");

            migrationBuilder.DropTable(
                name: "wb_nm_cards");
        }
    }
}
