using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Wb
{
    /// <inheritdoc />
    public partial class AddedWB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wb_campaigns",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    begin = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    views = table.Column<int>(type: "integer", nullable: false),
                    clicks = table.Column<int>(type: "integer", nullable: false),
                    frq = table.Column<double>(type: "double precision", nullable: false),
                    unique_users = table.Column<int>(type: "integer", nullable: false),
                    ctr = table.Column<double>(type: "double precision", nullable: false),
                    cpc = table.Column<double>(type: "double precision", nullable: false),
                    sum = table.Column<double>(type: "double precision", nullable: false),
                    atbs = table.Column<int>(type: "integer", nullable: false),
                    orders = table.Column<int>(type: "integer", nullable: false),
                    cr = table.Column<double>(type: "double precision", nullable: false),
                    shks = table.Column<int>(type: "integer", nullable: false),
                    sum_price = table.Column<int>(type: "integer", nullable: false),
                    advert_id = table.Column<int>(type: "integer", nullable: false),
                    detailed = table.Column<bool>(type: "boolean", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    create_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    change_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    start_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    daily_budget = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_campaigns", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wb_mp_stat_prices",
                columns: table => new
                {
                    internal_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    brand = table.Column<string>(type: "text", nullable: false),
                    seller = table.Column<string>(type: "text", nullable: false),
                    supplier_id = table.Column<int>(type: "integer", nullable: false),
                    color = table.Column<string>(type: "text", nullable: false),
                    balance = table.Column<int>(type: "integer", nullable: false),
                    balance_fbs = table.Column<int>(type: "integer", nullable: false),
                    comments = table.Column<int>(type: "integer", nullable: false),
                    rating = table.Column<int>(type: "integer", nullable: false),
                    final_price = table.Column<double>(type: "double precision", nullable: false),
                    final_price_max = table.Column<double>(type: "double precision", nullable: false),
                    final_price_min = table.Column<double>(type: "double precision", nullable: false),
                    final_price_average = table.Column<double>(type: "double precision", nullable: false),
                    final_price_median = table.Column<double>(type: "double precision", nullable: false),
                    basic_sale = table.Column<int>(type: "integer", nullable: false),
                    basic_price = table.Column<int>(type: "integer", nullable: false),
                    promo_sale = table.Column<int>(type: "integer", nullable: false),
                    client_sale = table.Column<int>(type: "integer", nullable: false),
                    client_price = table.Column<int>(type: "integer", nullable: false),
                    start_price = table.Column<int>(type: "integer", nullable: false),
                    sales = table.Column<int>(type: "integer", nullable: false),
                    sales_per_day_average = table.Column<double>(type: "double precision", nullable: false),
                    revenue = table.Column<int>(type: "integer", nullable: false),
                    revenue_potential = table.Column<int>(type: "integer", nullable: false),
                    revenue_average = table.Column<double>(type: "double precision", nullable: false),
                    lost_profit = table.Column<int>(type: "integer", nullable: false),
                    lost_profit_percent = table.Column<double>(type: "double precision", nullable: false),
                    days_in_stock = table.Column<int>(type: "integer", nullable: false),
                    days_with_sales = table.Column<int>(type: "integer", nullable: false),
                    average_if_in_stock = table.Column<double>(type: "double precision", nullable: false),
                    is_fbs = table.Column<int>(type: "integer", nullable: false),
                    subject_id = table.Column<int>(type: "integer", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false),
                    purchase = table.Column<int>(type: "integer", nullable: false),
                    purchase_after_return = table.Column<int>(type: "integer", nullable: false),
                    country = table.Column<string>(type: "text", nullable: false),
                    gender = table.Column<string>(type: "text", nullable: false),
                    sku_first_date = table.Column<string>(type: "text", nullable: false),
                    firstcommentdate = table.Column<string>(type: "text", nullable: false),
                    picscount = table.Column<int>(type: "integer", nullable: false),
                    has3d = table.Column<int>(type: "integer", nullable: false),
                    hasvideo = table.Column<int>(type: "integer", nullable: false),
                    commentsvaluation = table.Column<double>(type: "double precision", nullable: false),
                    cardratingval = table.Column<int>(type: "integer", nullable: false),
                    categories_last_count = table.Column<int>(type: "integer", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    category_position = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_mp_stat_prices", x => x.internal_id);
                });

            migrationBuilder.CreateTable(
                name: "wb_orders",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_change_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    supplier_article = table.Column<string>(type: "text", nullable: false),
                    tech_size = table.Column<string>(type: "text", nullable: false),
                    barcode = table.Column<string>(type: "text", nullable: false),
                    total_price = table.Column<double>(type: "double precision", nullable: false),
                    discount_percent = table.Column<double>(type: "double precision", nullable: false),
                    warehouse_name = table.Column<string>(type: "text", nullable: false),
                    region_name = table.Column<string>(type: "text", nullable: true),
                    income_id = table.Column<long>(type: "bigint", nullable: false),
                    odid = table.Column<long>(type: "bigint", nullable: false),
                    nm_id = table.Column<long>(type: "bigint", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    brand = table.Column<string>(type: "text", nullable: false),
                    is_cancel = table.Column<bool>(type: "boolean", nullable: false),
                    cancel_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    g_number = table.Column<string>(type: "text", nullable: false),
                    sticker = table.Column<string>(type: "text", nullable: false),
                    order_type = table.Column<string>(type: "text", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    spp = table.Column<double>(type: "double precision", nullable: true),
                    finished_price = table.Column<double>(type: "double precision", nullable: true),
                    price_with_disc = table.Column<double>(type: "double precision", nullable: true),
                    country_name = table.Column<string>(type: "text", nullable: true),
                    oblast_okrug_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_orders", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wb_reports",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    realizationreport_id = table.Column<int>(type: "integer", nullable: false),
                    date_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_to = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    create_dt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    currency_name = table.Column<string>(type: "text", nullable: true),
                    rrd_id = table.Column<long>(type: "bigint", nullable: false),
                    gi_id = table.Column<int>(type: "integer", nullable: false),
                    subject_name = table.Column<string>(type: "text", nullable: true),
                    nm_id = table.Column<int>(type: "integer", nullable: false),
                    brand_name = table.Column<string>(type: "text", nullable: true),
                    sa_name = table.Column<string>(type: "text", nullable: true),
                    ts_name = table.Column<string>(type: "text", nullable: true),
                    barcode = table.Column<string>(type: "text", nullable: true),
                    doc_type_name = table.Column<string>(type: "text", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: true),
                    retail_price = table.Column<double>(type: "double precision", nullable: true),
                    retail_amount = table.Column<double>(type: "double precision", nullable: true),
                    sale_percent = table.Column<int>(type: "integer", nullable: true),
                    commission_percent = table.Column<double>(type: "double precision", nullable: true),
                    office_name = table.Column<string>(type: "text", nullable: true),
                    supplier_oper_name = table.Column<string>(type: "text", nullable: true),
                    order_dt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sale_dt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    rr_dt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    shk_id = table.Column<long>(type: "bigint", nullable: true),
                    retail_price_withdisc_rub = table.Column<double>(type: "double precision", nullable: true),
                    delivery_amount = table.Column<int>(type: "integer", nullable: true),
                    return_amount = table.Column<int>(type: "integer", nullable: true),
                    delivery_rub = table.Column<double>(type: "double precision", nullable: true),
                    gi_box_type_name = table.Column<string>(type: "text", nullable: false),
                    product_discount_for_report = table.Column<double>(type: "double precision", nullable: true),
                    supplier_promo = table.Column<double>(type: "double precision", nullable: true),
                    rid = table.Column<long>(type: "bigint", nullable: true),
                    ppvz_spp_prc = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_kvw_prc_base = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_kvw_prc = table.Column<double>(type: "double precision", nullable: true),
                    sup_rating_prc_up = table.Column<double>(type: "double precision", nullable: true),
                    is_kgvp_v2 = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_sales_commission = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_for_pay = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_reward = table.Column<double>(type: "double precision", nullable: true),
                    acquiring_fee = table.Column<double>(type: "double precision", nullable: true),
                    acquiring_bank = table.Column<string>(type: "text", nullable: true),
                    ppvz_vw = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_vw_nds = table.Column<double>(type: "double precision", nullable: true),
                    ppvz_office_id = table.Column<int>(type: "integer", nullable: true),
                    ppvz_office_name = table.Column<string>(type: "text", nullable: true),
                    ppvz_supplier_id = table.Column<int>(type: "integer", nullable: true),
                    ppvz_supplier_name = table.Column<string>(type: "text", nullable: true),
                    ppvz_inn = table.Column<string>(type: "text", nullable: true),
                    declaration_number = table.Column<string>(type: "text", nullable: true),
                    bonus_type_name = table.Column<string>(type: "text", nullable: true),
                    sticker_id = table.Column<string>(type: "text", nullable: true),
                    site_country = table.Column<string>(type: "text", nullable: true),
                    penalty = table.Column<double>(type: "double precision", nullable: true),
                    additional_payment = table.Column<double>(type: "double precision", nullable: true),
                    rebill_logistic_cost = table.Column<double>(type: "double precision", nullable: true),
                    rebill_logistic_org = table.Column<string>(type: "text", nullable: true),
                    kiz = table.Column<string>(type: "text", nullable: true),
                    srid = table.Column<string>(type: "text", nullable: true),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wb_sales",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_change_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    supplier_article = table.Column<string>(type: "text", nullable: false),
                    tech_size = table.Column<string>(type: "text", nullable: false),
                    barcode = table.Column<string>(type: "text", nullable: false),
                    total_price = table.Column<float>(type: "real", nullable: false),
                    discount_percent = table.Column<int>(type: "integer", nullable: false),
                    is_supply = table.Column<bool>(type: "boolean", nullable: false),
                    is_realization = table.Column<bool>(type: "boolean", nullable: false),
                    promo_code_discount = table.Column<int>(type: "integer", nullable: false),
                    warehouse_name = table.Column<string>(type: "text", nullable: false),
                    country_name = table.Column<string>(type: "text", nullable: false),
                    oblast_okrug_name = table.Column<string>(type: "text", nullable: false),
                    region_name = table.Column<string>(type: "text", nullable: false),
                    income_id = table.Column<int>(type: "integer", nullable: true),
                    sale_id = table.Column<string>(type: "text", nullable: false),
                    odid = table.Column<long>(type: "bigint", nullable: false),
                    spp = table.Column<float>(type: "real", nullable: false),
                    for_pay = table.Column<float>(type: "real", nullable: false),
                    finished_price = table.Column<float>(type: "real", nullable: false),
                    price_with_disc = table.Column<float>(type: "real", nullable: false),
                    nm_id = table.Column<int>(type: "integer", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    brand = table.Column<string>(type: "text", nullable: false),
                    is_storno = table.Column<int>(type: "integer", nullable: false),
                    g_number = table.Column<string>(type: "text", nullable: false),
                    sticker = table.Column<string>(type: "text", nullable: false),
                    srid = table.Column<string>(type: "text", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_sales", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wb_stocks",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    last_change_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    supplier_article = table.Column<string>(type: "text", nullable: false),
                    tech_size = table.Column<string>(type: "text", nullable: false),
                    barcode = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    is_supply = table.Column<bool>(type: "boolean", nullable: false),
                    is_realization = table.Column<bool>(type: "boolean", nullable: false),
                    quantity_full = table.Column<int>(type: "integer", nullable: false),
                    warehouse_name = table.Column<string>(type: "text", nullable: false),
                    nm_id = table.Column<int>(type: "integer", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    days_on_site = table.Column<int>(type: "integer", nullable: false),
                    brand = table.Column<string>(type: "text", nullable: false),
                    sc_code = table.Column<string>(type: "text", nullable: false),
                    price = table.Column<int>(type: "integer", nullable: false),
                    discount = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_stocks", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wb_campaigns_booster_stat",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    nm = table.Column<int>(type: "integer", nullable: false),
                    avg_position = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    campaign_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_campaigns_booster_stat", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_campaigns_booster_stat_wb_campaigns_campaign_id",
                        column: x => x.campaign_id,
                        principalTable: "wb_campaigns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_campaigns_day",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    views = table.Column<int>(type: "integer", nullable: false),
                    clicks = table.Column<int>(type: "integer", nullable: false),
                    frq = table.Column<double>(type: "double precision", nullable: false),
                    unique_users = table.Column<int>(type: "integer", nullable: false),
                    ctr = table.Column<double>(type: "double precision", nullable: false),
                    cpc = table.Column<double>(type: "double precision", nullable: false),
                    sum = table.Column<double>(type: "double precision", nullable: false),
                    atbs = table.Column<int>(type: "integer", nullable: false),
                    orders = table.Column<int>(type: "integer", nullable: false),
                    cr = table.Column<double>(type: "double precision", nullable: false),
                    shks = table.Column<int>(type: "integer", nullable: false),
                    sum_price = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    campaign_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_campaigns_day", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_campaigns_day_wb_campaigns_campaign_id",
                        column: x => x.campaign_id,
                        principalTable: "wb_campaigns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_campaigns_app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    views = table.Column<int>(type: "integer", nullable: false),
                    clicks = table.Column<int>(type: "integer", nullable: false),
                    frq = table.Column<double>(type: "double precision", nullable: false),
                    unique_users = table.Column<int>(type: "integer", nullable: false),
                    ctr = table.Column<double>(type: "double precision", nullable: false),
                    cpc = table.Column<double>(type: "double precision", nullable: false),
                    sum = table.Column<double>(type: "double precision", nullable: false),
                    atbs = table.Column<int>(type: "integer", nullable: false),
                    orders = table.Column<int>(type: "integer", nullable: false),
                    cr = table.Column<double>(type: "double precision", nullable: false),
                    shks = table.Column<int>(type: "integer", nullable: false),
                    sum_price = table.Column<int>(type: "integer", nullable: false),
                    app_type = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    day_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_campaigns_app", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_campaigns_app_wb_campaigns_day_day_id",
                        column: x => x.day_id,
                        principalTable: "wb_campaigns_day",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wb_campaigns_nm",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    views = table.Column<int>(type: "integer", nullable: false),
                    clicks = table.Column<int>(type: "integer", nullable: false),
                    frq = table.Column<double>(type: "double precision", nullable: false),
                    unique_users = table.Column<int>(type: "integer", nullable: false),
                    ctr = table.Column<double>(type: "double precision", nullable: false),
                    cpc = table.Column<double>(type: "double precision", nullable: false),
                    sum = table.Column<double>(type: "double precision", nullable: false),
                    atbs = table.Column<int>(type: "integer", nullable: false),
                    orders = table.Column<int>(type: "integer", nullable: false),
                    cr = table.Column<double>(type: "double precision", nullable: false),
                    shks = table.Column<int>(type: "integer", nullable: false),
                    sum_price = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    nm_id = table.Column<int>(type: "integer", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    app_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wb_campaigns_nm", x => x.id);
                    table.ForeignKey(
                        name: "fk_wb_campaigns_nm_wb_campaigns_app_app_id",
                        column: x => x.app_id,
                        principalTable: "wb_campaigns_app",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_wb_campaigns_app_day_id",
                table: "wb_campaigns_app",
                column: "day_id");

            migrationBuilder.CreateIndex(
                name: "ix_wb_campaigns_booster_stat_campaign_id",
                table: "wb_campaigns_booster_stat",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "ix_wb_campaigns_day_campaign_id",
                table: "wb_campaigns_day",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "ix_wb_campaigns_nm_app_id",
                table: "wb_campaigns_nm",
                column: "app_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wb_campaigns_booster_stat");

            migrationBuilder.DropTable(
                name: "wb_campaigns_nm");

            migrationBuilder.DropTable(
                name: "wb_mp_stat_prices");

            migrationBuilder.DropTable(
                name: "wb_orders");

            migrationBuilder.DropTable(
                name: "wb_reports");

            migrationBuilder.DropTable(
                name: "wb_sales");

            migrationBuilder.DropTable(
                name: "wb_stocks");

            migrationBuilder.DropTable(
                name: "wb_campaigns_app");

            migrationBuilder.DropTable(
                name: "wb_campaigns_day");

            migrationBuilder.DropTable(
                name: "wb_campaigns");
        }
    }
}
