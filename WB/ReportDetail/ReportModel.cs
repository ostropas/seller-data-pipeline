using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MarketplaceAnalytics.WB.ReportDetail
{
    public class ReportModel : IAdditionalModelInfo
    {
        public int realizationreport_id { get; set; }
        public DateTime date_from { get; set; }
        public DateTime date_to { get; set; }
        public DateTime create_dt { get; set; }
        public string? currency_name { get; set; }
        public long rrd_id { get; set; }
        public int gi_id { get; set; }
        public string? subject_name { get; set; }
        public int nm_id { get; set; }
        public string? brand_name { get; set; }
        public string? sa_name { get; set; }
        public string? ts_name { get; set; }
        public string? barcode { get; set; }
        public string? doc_type_name { get; set; }
        public int? quantity { get; set; }
        public decimal? retail_price { get; set; }
        public decimal? retail_amount { get; set; }
        public int? sale_percent { get; set; }
        public double? commission_percent { get; set; }
        public string? office_name { get; set; }
        public string? supplier_oper_name { get; set; }
        public DateTime? order_dt { get; set; }
        public DateTime? sale_dt { get; set; }
        public DateTime? rr_dt { get; set; }
        public long? shk_id { get; set; }
        public decimal? retail_price_withdisc_rub { get; set; }
        public int? delivery_amount { get; set; }
        public int? return_amount { get; set; }
        public decimal? delivery_rub { get; set; }
        public string gi_box_type_name { get; set; } = string.Empty;
        public double? product_discount_for_report { get; set; }
        public double? supplier_promo { get; set; }
        public long? rid { get; set; }
        public double? ppvz_spp_prc { get; set; }
        public double? ppvz_kvw_prc_base { get; set; }
        public double? ppvz_kvw_prc { get; set; }
        public double? sup_rating_prc_up { get; set; }
        public double? is_kgvp_v2 { get; set; }
        public decimal? ppvz_sales_commission { get; set; }
        public decimal? ppvz_for_pay { get; set; }
        public decimal? ppvz_reward { get; set; }
        public decimal? acquiring_fee { get; set; }
        public string? acquiring_bank { get; set; }
        public decimal? ppvz_vw { get; set; }
        public decimal? ppvz_vw_nds { get; set; }
        public int? ppvz_office_id { get; set; }
        public string? ppvz_office_name { get; set; }
        public int? ppvz_supplier_id { get; set; }
        public string? ppvz_supplier_name { get; set; }
        public string? ppvz_inn { get; set; }
        public string? declaration_number { get; set; }
        public string? bonus_type_name { get; set; }
        public string? sticker_id { get; set; }
        public string? site_country { get; set; }
        public decimal? penalty { get; set; }
        public decimal? additional_payment { get; set; }
        public decimal? rebill_logistic_cost { get; set; }
        public string? rebill_logistic_org { get; set; }
        public string? kiz { get; set; }
        public string? srid { get; set; }

        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }
}
