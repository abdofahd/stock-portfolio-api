namespace StockPortfolio.Api.DTOs.Stock
{
    // A null property means "do not change this value".
    public class PatchUpdateStockDto
    {
        public string? Symbol { get; set; }
        public string? CompanyName { get; set; }
        public decimal? Purchase { get; set; }
    }
}
