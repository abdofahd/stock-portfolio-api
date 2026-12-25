using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using StockPortfolio.Api.Data;
using StockPortfolio.Api.Interfaces;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Services
{
    public class IdempotencyService : IIdempotencyService
    {
        private static readonly TimeSpan KeyLifetime = TimeSpan.FromHours(24);
        private readonly AppDBContext _context;

        public IdempotencyService(AppDBContext context)
        {
            _context = context;
        }

        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
        {
            return _context.Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task<bool> TryReserveAsync(IdempotencyRecord record, CancellationToken cancellationToken)
        {
            var cutoff = DateTime.UtcNow - KeyLifetime;
            await _context.IdempotencyRecords
                .Where(r => r.UserName == record.UserName && r.Key == record.Key && r.CreatedAtUtc < cutoff)
                .ExecuteDeleteAsync(cancellationToken);

            _context.IdempotencyRecords.Add(record);
            try
            {
                // The primary key decides which request gets the key.
                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
            {
                _context.ChangeTracker.Clear();
                return false;
            }
        }

        public Task<IdempotencyRecord?> GetAsync(string userName, string key, CancellationToken cancellationToken)
        {
            return _context.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.UserName == userName && r.Key == key, cancellationToken);
        }

        public Task SaveResponseAsync(CancellationToken cancellationToken)
        {
            return _context.SaveChangesAsync(cancellationToken);
        }
    }
}
