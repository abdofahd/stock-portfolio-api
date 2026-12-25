using System.ComponentModel.DataAnnotations;

namespace StockPortfolio.Api.Helpers
{
    public class QueryObject
    {
        public string? Symbol { get; set; } = null;
        public string? CompanyName { get; set; } = null;
        public string? SortBy { get; set; } = null;
        public bool isDescending { get; set; } = false;
        // The upper limit keeps the skip calculation from overflowing.
        [Range(1, 1000000)]
        public int PageNumber { get; set; } = 1;
        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
    }
}
