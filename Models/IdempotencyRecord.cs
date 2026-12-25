namespace StockPortfolio.Api.Models
{
    public class IdempotencyRecord
    {
        public string UserName { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string RequestHash { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public string? ResponseBody { get; set; }
        public string? ContentType { get; set; }
        public string? Location { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
