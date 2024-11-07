using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Configurable.Tokens
{
    public class OzonTokensModel
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        public string ClientId { get; set; }
        public string ApiKey { get; set; }
        public string Name { get; set; }
        public string GroupName { get; set; }
    }
}
