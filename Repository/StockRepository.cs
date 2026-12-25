using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StockPortfolio.Api.Data;
using StockPortfolio.Api.DTOs.Stock;
using StockPortfolio.Api.Helpers;
using StockPortfolio.Api.Interfaces;
using StockPortfolio.Api.Mappers;
using StockPortfolio.Api.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace StockPortfolio.Api.Repository
{
    public class StockRepository : IStockRepository
    {
        private readonly AppDBContext _context;
        public StockRepository(AppDBContext context)
        {
            _context = context;
        }

        public async Task<Stock> CreateStockAsync(CreateStockRequestDto stockDto)
        {
            var stockModel = stockDto.ToStockFromCreateDTO();
            _context.Stocks.Add(stockModel);
            await _context.SaveChangesAsync();
            return stockModel;
        }

        public async Task<DeleteStockResult> DeleteStockAsync(int id)
        {
            var stockModel = await _context.Stocks.FirstOrDefaultAsync(s => s.Id == id);
            if (stockModel == null)
            {
                return DeleteStockResult.NotFound;
            }
            _context.Stocks.Remove(stockModel);
            try
            {
                await _context.SaveChangesAsync();
            }
            // The foreign key refuses the delete, also when a comment is added at the same moment.
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 } sql
                && sql.Message.Contains("FK_Comments_Stocks_StockId"))
            {
                return DeleteStockResult.HasComments;
            }
            return DeleteStockResult.Deleted;
        }

        public async Task<List<Stock>> GetAllStocksAsync(QueryObject query)
        {
            var stocks = _context.Stocks.Include(s => s.Comments).AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Symbol))
            {
                stocks = stocks.Where(s => s.Symbol.Contains(query.Symbol));
            }

            if (!string.IsNullOrWhiteSpace(query.CompanyName))
            {
                stocks = stocks.Where(s => s.CompanyName.Contains(query.CompanyName));
            }

            if (query.SortBy?.Equals("Symbol", StringComparison.OrdinalIgnoreCase) == true)
            {
                stocks = query.isDescending
                    ? stocks.OrderByDescending(s => s.Symbol)
                    : stocks.OrderBy(s => s.Symbol);
            }
            else
            {
                stocks = stocks.OrderBy(s => s.Id);
            }

            var skipNumber = (query.PageNumber - 1) * query.PageSize;

            return await stocks.Skip(skipNumber).Take(query.PageSize).ToListAsync();
        }


        public async Task<Stock?> GetStockByIdAsync(int id)
        {
            var stockModel = await _context.Stocks.Include(s => s.Comments).FirstOrDefaultAsync(s => s.Id == id);
            if (stockModel == null)
            {
                return null;
            }
            return stockModel;
        }

        public async Task<bool> StockExists(int id)
        {
            return await _context.Stocks.AnyAsync(s => s.Id == id);
        }

        public async Task<Stock?> PatchStockAsync(int id, PatchUpdateStockDto stockDto)
        {
            var stockModel = await _context.Stocks.Include(s => s.Comments).FirstOrDefaultAsync(s => s.Id == id);
            if (stockModel == null)
            {
                return null;
            }

            stockModel.Symbol = stockDto.Symbol ?? stockModel.Symbol;
            stockModel.CompanyName = stockDto.CompanyName ?? stockModel.CompanyName;
            stockModel.Purchase = stockDto.Purchase ?? stockModel.Purchase;
            await _context.SaveChangesAsync();
            return stockModel;
        }

        public async Task<Stock?> UpdateStockAsync(int id, UpdateStockRequestDto stockDto)
        {
            var currrentStock = await _context.Stocks.Include(s => s.Comments).FirstOrDefaultAsync(s => s.Id == id);
            if (currrentStock == null)
            {
                return null;
            }

            currrentStock.Symbol = stockDto.Symbol;
            currrentStock.CompanyName = stockDto.CompanyName;
            currrentStock.Purchase = stockDto.Purchase;
            currrentStock.LastDiv = stockDto.LastDiv;
            currrentStock.Industry = stockDto.Industry;
            currrentStock.MarketCap = stockDto.MarketCap;
            await _context.SaveChangesAsync();
            return currrentStock;
        }
    }
}
