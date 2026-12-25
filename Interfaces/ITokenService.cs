using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Interfaces
{
    public interface ITokenService
    {
        string CreateToken(AppUser user);
    }
}
