using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace StockPortfolio.Api.Extensions
{
    public static class ClaimsExtensions
    {
        public static string? GetUsername(this ClaimsPrincipal user)
        {
            return user.FindFirstValue(ClaimTypes.Name)
                ?? user.FindFirstValue(JwtRegisteredClaimNames.UniqueName);
        }
    }
}
