using System.ComponentModel.DataAnnotations.Schema;

namespace StockPortfolio.Api.Models
{
    [Table("Portfolios")]
    public class Portfolio
    {
        public string AppUserId { get; set; } = string.Empty;
        public int StockId { get; set; }
        public Stock Stock { get; set; } = null!;
        public AppUser AppUser { get; set; } = null!;




    }
}
