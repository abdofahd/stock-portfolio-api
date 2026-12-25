using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StockPortfolio.Api.Data;
using StockPortfolio.Api.Interfaces;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Repository
{
    public class PortfolioRepository : IPortfolioRepository
    {
        private readonly AppDBContext _context;
        public PortfolioRepository(AppDBContext context)
        {
            _context = context;
        }

        public async Task<List<Stock>> GetUserPortfolioAsync(string appUserId)
        {
            return await _context.Stocks
                .AsNoTracking()
                .Include(s => s.Comments)
                .Where(s => _context.Portfolios.Any(p => p.AppUserId == appUserId && p.StockId == s.Id))
                .ToListAsync();
        }

        public async Task<bool> PortfolioExistsAsync(string appUserId, int stockId)
        {
            return await _context.Portfolios
                .AnyAsync(p => p.AppUserId == appUserId && p.StockId == stockId);
        }

        public async Task<Portfolio?> CreateAsync(Portfolio portfolio)
        {
            _context.Portfolios.Add(portfolio);
            try
            {
                await _context.SaveChangesAsync();
            }
            // Another request added the same stock first.
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
            {
                return null;
            }
            return portfolio;
        }

        public async Task<Portfolio?> DeleteAsync(string appUserId, int stockId)
        {
            var portfolio = await _context.Portfolios
                .FirstOrDefaultAsync(p => p.AppUserId == appUserId && p.StockId == stockId);
            if (portfolio == null)
            {
                return null;
            }
            _context.Portfolios.Remove(portfolio);
            await _context.SaveChangesAsync();
            return portfolio;
        }
    }
}
