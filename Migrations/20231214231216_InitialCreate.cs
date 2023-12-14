using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MarketplaceAnalytics.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ozon_analytics",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ozon_id = table.Column<string>(type: "text", nullable: false),
                    ozon_name = table.Column<string>(type: "text", nullable: false),
                    ozon_date = table.Column<string>(type: "text", nullable: false),
                    hits_view_search = table.Column<float>(type: "real", nullable: false),
                    hits_view_pdp = table.Column<float>(type: "real", nullable: false),
                    hits_view = table.Column<float>(type: "real", nullable: false),
                    hits_tocart_search = table.Column<float>(type: "real", nullable: false),
                    hits_tocart_pdp = table.Column<float>(type: "real", nullable: false),
                    hits_tocart = table.Column<float>(type: "real", nullable: false),
                    session_view_search = table.Column<float>(type: "real", nullable: false),
                    session_view_pdp = table.Column<float>(type: "real", nullable: false),
                    session_view = table.Column<float>(type: "real", nullable: false),
                    conv_tocart_search = table.Column<float>(type: "real", nullable: false),
                    conv_tocart_pdp = table.Column<float>(type: "real", nullable: false),
                    conv_tocart = table.Column<float>(type: "real", nullable: false),
                    revenue = table.Column<float>(type: "real", nullable: false),
                    returns = table.Column<float>(type: "real", nullable: false),
                    cancellations = table.Column<float>(type: "real", nullable: false),
                    ordered_units = table.Column<float>(type: "real", nullable: false),
                    delivered_units = table.Column<float>(type: "real", nullable: false),
                    position_category = table.Column<float>(type: "real", nullable: false),
                    adv_view_pdp = table.Column<float>(type: "real", nullable: false),
                    adv_view_search_category = table.Column<float>(type: "real", nullable: false),
                    adv_view_all = table.Column<float>(type: "real", nullable: false),
                    adv_sum_all = table.Column<float>(type: "real", nullable: false),
                    postings = table.Column<float>(type: "real", nullable: false),
                    postings_premium = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_analytics", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ozon_daily_delivery_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    order_number = table.Column<string>(type: "text", nullable: false),
                    posting_number = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    cancel_reason_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    in_process_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_daily_delivery_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ozon_delivery_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    order_number = table.Column<string>(type: "text", nullable: false),
                    posting_number = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    cancel_reason_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    in_process_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_delivery_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ozon_stocks",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sku = table.Column<long>(type: "bigint", nullable: false),
                    warehouse_name = table.Column<string>(type: "text", nullable: false),
                    item_code = table.Column<string>(type: "text", nullable: false),
                    item_name = table.Column<string>(type: "text", nullable: false),
                    promised_amount = table.Column<int>(type: "integer", nullable: false),
                    free_to_sell_amount = table.Column<int>(type: "integer", nullable: false),
                    reserved_amount = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_stocks", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ozon_supply_orders",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    created_at = table.Column<string>(type: "text", nullable: false),
                    preferred_supply_date_from = table.Column<string>(type: "text", nullable: false),
                    preferred_supply_date_to = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    supply_order_id = table.Column<long>(type: "bigint", nullable: false),
                    supply_order_number = table.Column<string>(type: "text", nullable: false),
                    time_left_to_prepare_supply = table.Column<long>(type: "bigint", nullable: false),
                    time_left_to_select_supply_variant = table.Column<long>(type: "bigint", nullable: false),
                    total_items_count = table.Column<int>(type: "integer", nullable: false),
                    total_quantity = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    update_status_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_supply_orders", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ozon_daily_delivery_analytics_data",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    region = table.Column<string>(type: "text", nullable: false),
                    city = table.Column<string>(type: "text", nullable: false),
                    delivery_type = table.Column<string>(type: "text", nullable: false),
                    is_premium = table.Column<bool>(type: "boolean", nullable: false),
                    payment_type_group_name = table.Column<string>(type: "text", nullable: false),
                    warehouse_id = table.Column<long>(type: "bigint", nullable: false),
                    warehouse_name = table.Column<string>(type: "text", nullable: false),
                    is_legal = table.Column<bool>(type: "boolean", nullable: false),
                    delivery_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_daily_delivery_analytics_data", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_daily_delivery_analytics_data_ozon_daily_delivery_item",
                        column: x => x.delivery_id,
                        principalTable: "ozon_daily_delivery_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_daily_delivery_financial_data",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    delivery_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_daily_delivery_financial_data", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_daily_delivery_financial_data_ozon_daily_delivery_item",
                        column: x => x.delivery_id,
                        principalTable: "ozon_daily_delivery_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_daily_products",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sku = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    offer_id = table.Column<string>(type: "text", nullable: false),
                    price = table.Column<string>(type: "text", nullable: false),
                    currency_code = table.Column<string>(type: "text", nullable: false),
                    delivery_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_daily_products", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_daily_products_ozon_daily_delivery_items_delivery_id",
                        column: x => x.delivery_id,
                        principalTable: "ozon_daily_delivery_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_delivery_analytics_data",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    region = table.Column<string>(type: "text", nullable: false),
                    city = table.Column<string>(type: "text", nullable: false),
                    delivery_type = table.Column<string>(type: "text", nullable: false),
                    is_premium = table.Column<bool>(type: "boolean", nullable: false),
                    payment_type_group_name = table.Column<string>(type: "text", nullable: false),
                    warehouse_id = table.Column<long>(type: "bigint", nullable: false),
                    warehouse_name = table.Column<string>(type: "text", nullable: false),
                    is_legal = table.Column<bool>(type: "boolean", nullable: false),
                    delivery_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_delivery_analytics_data", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_delivery_analytics_data_ozon_delivery_items_delivery_id",
                        column: x => x.delivery_id,
                        principalTable: "ozon_delivery_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_delivery_financial_data",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    delivery_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_delivery_financial_data", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_delivery_financial_data_ozon_delivery_items_delivery_id",
                        column: x => x.delivery_id,
                        principalTable: "ozon_delivery_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_products",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sku = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    offer_id = table.Column<string>(type: "text", nullable: false),
                    price = table.Column<string>(type: "text", nullable: false),
                    currency_code = table.Column<string>(type: "text", nullable: false),
                    delivery_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_products", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_products_ozon_delivery_items_delivery_id",
                        column: x => x.delivery_id,
                        principalTable: "ozon_delivery_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_order_supply_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    icon_path = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    offer_id = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<long>(type: "bigint", nullable: false),
                    sku = table.Column<long>(type: "bigint", nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_order_supply_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_order_supply_items_ozon_supply_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "ozon_supply_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_order_supply_warehouse",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    address = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    warehouse_id = table.Column<long>(type: "bigint", nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_order_supply_warehouse", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_order_supply_warehouse_ozon_supply_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "ozon_supply_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_daily_financial_product",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    commission_amount = table.Column<double>(type: "double precision", nullable: false),
                    commission_percent = table.Column<long>(type: "bigint", nullable: false),
                    payout = table.Column<double>(type: "double precision", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    currency_code = table.Column<string>(type: "text", nullable: false),
                    old_price = table.Column<double>(type: "double precision", nullable: false),
                    price = table.Column<double>(type: "double precision", nullable: false),
                    total_discount_value = table.Column<double>(type: "double precision", nullable: false),
                    total_discount_percent = table.Column<double>(type: "double precision", nullable: false),
                    quantity = table.Column<long>(type: "bigint", nullable: false),
                    client_price = table.Column<string>(type: "text", nullable: false),
                    financial_data_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_daily_financial_product", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_daily_financial_product_ozon_daily_delivery_financial_",
                        column: x => x.financial_data_id,
                        principalTable: "ozon_daily_delivery_financial_data",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ozon_financial_product",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    commission_amount = table.Column<double>(type: "double precision", nullable: false),
                    commission_percent = table.Column<long>(type: "bigint", nullable: false),
                    payout = table.Column<double>(type: "double precision", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    currency_code = table.Column<string>(type: "text", nullable: false),
                    old_price = table.Column<double>(type: "double precision", nullable: false),
                    price = table.Column<double>(type: "double precision", nullable: false),
                    total_discount_value = table.Column<double>(type: "double precision", nullable: false),
                    total_discount_percent = table.Column<double>(type: "double precision", nullable: false),
                    quantity = table.Column<long>(type: "bigint", nullable: false),
                    client_price = table.Column<string>(type: "text", nullable: false),
                    financial_data_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ozon_financial_product", x => x.id);
                    table.ForeignKey(
                        name: "fk_ozon_financial_product_ozon_delivery_financial_data_financi",
                        column: x => x.financial_data_id,
                        principalTable: "ozon_delivery_financial_data",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_ozon_daily_delivery_analytics_data_delivery_id",
                table: "ozon_daily_delivery_analytics_data",
                column: "delivery_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_daily_delivery_financial_data_delivery_id",
                table: "ozon_daily_delivery_financial_data",
                column: "delivery_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_daily_financial_product_financial_data_id",
                table: "ozon_daily_financial_product",
                column: "financial_data_id");

            migrationBuilder.CreateIndex(
                name: "ix_ozon_daily_products_delivery_id",
                table: "ozon_daily_products",
                column: "delivery_id");

            migrationBuilder.CreateIndex(
                name: "ix_ozon_delivery_analytics_data_delivery_id",
                table: "ozon_delivery_analytics_data",
                column: "delivery_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_delivery_financial_data_delivery_id",
                table: "ozon_delivery_financial_data",
                column: "delivery_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_financial_product_financial_data_id",
                table: "ozon_financial_product",
                column: "financial_data_id");

            migrationBuilder.CreateIndex(
                name: "ix_ozon_order_supply_items_order_id",
                table: "ozon_order_supply_items",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_ozon_order_supply_warehouse_order_id",
                table: "ozon_order_supply_warehouse",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ozon_products_delivery_id",
                table: "ozon_products",
                column: "delivery_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ozon_analytics");

            migrationBuilder.DropTable(
                name: "ozon_daily_delivery_analytics_data");

            migrationBuilder.DropTable(
                name: "ozon_daily_financial_product");

            migrationBuilder.DropTable(
                name: "ozon_daily_products");

            migrationBuilder.DropTable(
                name: "ozon_delivery_analytics_data");

            migrationBuilder.DropTable(
                name: "ozon_financial_product");

            migrationBuilder.DropTable(
                name: "ozon_order_supply_items");

            migrationBuilder.DropTable(
                name: "ozon_order_supply_warehouse");

            migrationBuilder.DropTable(
                name: "ozon_products");

            migrationBuilder.DropTable(
                name: "ozon_stocks");

            migrationBuilder.DropTable(
                name: "ozon_daily_delivery_financial_data");

            migrationBuilder.DropTable(
                name: "ozon_delivery_financial_data");

            migrationBuilder.DropTable(
                name: "ozon_supply_orders");

            migrationBuilder.DropTable(
                name: "ozon_daily_delivery_items");

            migrationBuilder.DropTable(
                name: "ozon_delivery_items");
        }
    }
}
