using StockPortfolio.Api.DTOs.Stock;
using StockPortfolio.Api.Helpers;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Interfaces
{
    public interface IStockRepository
    {
        Task<List<Stock>> GetAllStocksAsync(QueryObject query);
        Task<Stock?> GetStockByIdAsync(int id);
        Task<Stock> CreateStockAsync(CreateStockRequestDto StockDto);
        Task<Stock?> UpdateStockAsync(int id, UpdateStockRequestDto stockDto);
        Task<Stock?> PatchStockAsync(int id, PatchUpdateStockDto stockDto);
        Task<DeleteStockResult> DeleteStockAsync(int id);
        Task<bool> StockExists(int id); 

    }
}
