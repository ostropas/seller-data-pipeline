using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.ReportDetail
{
    public class ReportModel {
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
        public double? retail_price { get; set; }
        public double? retail_amount { get; set; }
        public int? sale_percent { get; set; }
        public double? commission_percent { get; set; }
        public string? office_name { get; set; }
        public string? supplier_oper_name { get; set; }
        public DateTime? order_dt { get; set; }
        public DateTime? sale_dt { get; set; }
        public DateTime? rr_dt { get; set; }
        public long? shk_id { get; set; }
        public double? retail_price_withdisc_rub { get; set; }
        public int? delivery_amount { get; set; }
        public int? return_amount { get; set; }
        public double? delivery_rub { get; set; }
        public string gi_box_type_name { get; set; }
        public double? product_discount_for_report { get; set; }
        public double? supplier_promo { get; set; }
        public long? rid { get; set; }
        public double? ppvz_spp_prc { get; set; }
        public double? ppvz_kvw_prc_base { get; set; }
        public double? ppvz_kvw_prc { get; set; }
        public double? sup_rating_prc_up { get; set; }
        public double? is_kgvp_v2 { get; set; }
        public double? ppvz_sales_commission { get; set; }
        public double? ppvz_for_pay { get; set; }
        public double? ppvz_reward { get; set; }
        public double? acquiring_fee { get; set; }
        public string? acquiring_bank { get; set; }
        public double? ppvz_vw { get; set; }
        public double? ppvz_vw_nds { get; set; }
        public int? ppvz_office_id { get; set; }
        public string? ppvz_office_name { get; set; }
        public int? ppvz_supplier_id { get; set; }
        public string? ppvz_supplier_name { get; set; }
        public string? ppvz_inn { get; set; }
        public string? declaration_number { get; set; }
        public string? bonus_type_name { get; set; }
        public string? sticker_id { get; set; }
        public string? site_country { get; set; }
        public double? penalty { get; set; }
        public double? additional_payment { get; set; }
        public double? rebill_logistic_cost { get; set; }
        public string? rebill_logistic_org { get; set; }
        public string? kiz { get; set; }
        public string? srid { get; set; }

        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
    }
}
