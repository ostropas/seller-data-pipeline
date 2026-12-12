using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.Campaigns
{
    public class CampaignResponse
    {
        public DateTime endTime { get; set; }
        public DateTime createTime { get; set; }
        public DateTime changeTime { get; set; }
        public DateTime startTime { get; set; }
        public string name { get; set; } = string.Empty;
        public int dailyBudget { get; set; }
        public long advertId { get; set; }
        public int status { get; set; }
        public int type { get; set; }
    }

    [Table("wb_campaigns_app")]
    public class App
    {
        public int views { get; set; }
        public int clicks { get; set; }
        public double frq { get; set; }
        public int unique_users { get; set; }
        public double ctr { get; set; }
        public decimal cpc { get; set; }
        public decimal sum { get; set; }
        public int atbs { get; set; }
        public int orders { get; set; }
        public double cr { get; set; }
        public int shks { get; set; }
        public int sum_price { get; set; }
        public List<Nm> nm { get; set; } = new();
        public int appType { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        [ForeignKey("Day")]
        public long day_id { get; set; }
        public virtual Day Day { get; set; } = null!;
    }

    [Table("wb_campaigns_booster_stat")]
    public class BoosterStat
    {
        public DateTime date { get; set; }
        public int nm { get; set; }
        public int avg_position { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        [ForeignKey("Campaign")]
        public long campaign_id { get; set; }
        public virtual CampaignInfoModel Campaign { get; set; } = null!;
    }

    [Table("wb_campaigns_day")]
    public class Day
    {
        public DateTime date { get; set; }
        public int views { get; set; }
        public int clicks { get; set; }
        public double frq { get; set; }
        public int unique_users { get; set; }
        public double ctr { get; set; }
        public decimal cpc { get; set; }
        public decimal sum { get; set; }
        public int atbs { get; set; }
        public int orders { get; set; }
        public double cr { get; set; }
        public int shks { get; set; }
        public int sum_price { get; set; }
        public List<App> apps { get; set; } = new();
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        [ForeignKey("Campaign")]
        public long campaign_id { get; set; }
        public virtual CampaignInfoModel Campaign { get; set; } = null!;
    }

    [Table("wb_campaigns_nm")]
    public class Nm
    {
        public int views { get; set; }
        public int clicks { get; set; }
        public double frq { get; set; }
        public int unique_users { get; set; }
        public double ctr { get; set; }
        public decimal cpc { get; set; }
        public decimal sum { get; set; }
        public int atbs { get; set; }
        public int orders { get; set; }
        public double cr { get; set; }
        public int shks { get; set; }
        public int sum_price { get; set; }
        public string name { get; set; } = string.Empty;
        public int nmId { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("App")]
        public long app_id { get; set; }
        public virtual App App { get; set; } = null!;
    }

    [Table("wb_campaigns")]
    public class CampaignInfoModel : IAdditionalModelInfo, IDailySnapshot
    {
        public DateTime begin { get; set; }
        public DateTime end { get; set; }
        public int views { get; set; }
        public int clicks { get; set; }
        public double frq { get; set; }
        public int unique_users { get; set; }
        public double ctr { get; set; }
        public decimal cpc { get; set; }
        public decimal sum { get; set; }
        public int atbs { get; set; }
        public int orders { get; set; }
        public double cr { get; set; }
        public int shks { get; set; }
        public int sum_price { get; set; }
        public List<Day> days { get; set; } = new();
        public List<BoosterStat> boosterStats { get; set; } = new();
        public int advertId { get; set; }
        public bool detailed { get; set; }
        public DateTime update_time { get; set; }
        public DateOnly snapshot_date { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }


        public DateTime endTime { get; set; }
        public DateTime createTime { get; set; }
        public DateTime changeTime { get; set; }
        public DateTime startTime { get; set; }
        public string name { get; set; } = string.Empty;
        public int dailyBudget { get; set; }
        public int status { get; set; }
        public int type { get; set; }
        public string store_id { get; set; } = string.Empty;
    }

}
