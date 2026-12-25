using Microsoft.EntityFrameworkCore.Storage;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Interfaces
{
    public interface IIdempotencyService
    {
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
        Task<bool> TryReserveAsync(IdempotencyRecord record, CancellationToken cancellationToken);
        Task<IdempotencyRecord?> GetAsync(string userName, string key, CancellationToken cancellationToken);
        Task SaveResponseAsync(CancellationToken cancellationToken);
    }
}
