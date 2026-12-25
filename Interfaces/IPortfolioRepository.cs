using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Interfaces
{
    public interface IPortfolioRepository
    {
        Task<List<Stock>> GetUserPortfolioAsync(string appUserId);
        Task<bool> PortfolioExistsAsync(string appUserId, int stockId);
        Task<Portfolio?> CreateAsync(Portfolio portfolio);
        Task<Portfolio?> DeleteAsync(string appUserId, int stockId);
    }
}
