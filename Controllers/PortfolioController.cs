using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StockPortfolio.Api.Extensions;
using StockPortfolio.Api.Interfaces;
using StockPortfolio.Api.Mappers;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PortfolioController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IStockRepository _stockRepository;
        private readonly IPortfolioRepository _portfolioRepository;
        public PortfolioController(UserManager<AppUser> userManager, IStockRepository stockRepository, IPortfolioRepository portfolioRepository)
        {
            _userManager = userManager;
            _stockRepository = stockRepository;
            _portfolioRepository = portfolioRepository;
        }

        // The token has no user id, so we find the user by the username claim.
        private async Task<AppUser?> GetCurrentUserAsync()
        {
            var userName = User.GetUsername();
            if (string.IsNullOrEmpty(userName))
            {
                return null;
            }
            return await _userManager.FindByNameAsync(userName);
        }

        [HttpGet]
        public async Task<IActionResult> getUserPortfolio()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }
            var stocks = await _portfolioRepository.GetUserPortfolioAsync(user.Id);
            return Ok(stocks.Select(s => s.ToStockDto()));
        }

        [HttpPost("{stockId:int}")]
        public async Task<IActionResult> addToPortfolio([FromRoute] int stockId)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }
            if (!await _stockRepository.StockExists(stockId))
            {
                return NotFound("Stock not found");
            }
            if (await _portfolioRepository.PortfolioExistsAsync(user.Id, stockId))
            {
                return BadRequest("Stock is already in your portfolio");
            }
            var created = await _portfolioRepository.CreateAsync(new Portfolio { AppUserId = user.Id, StockId = stockId });
            if (created == null)
            {
                return BadRequest("Stock is already in your portfolio");
            }
            return StatusCode(StatusCodes.Status201Created);
        }

        [HttpDelete("{stockId:int}")]
        public async Task<IActionResult> removeFromPortfolio([FromRoute] int stockId)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }
            var deleted = await _portfolioRepository.DeleteAsync(user.Id, stockId);
            if (deleted == null)
            {
                return NotFound("Stock is not in your portfolio");
            }
            return Ok();
        }
    }
}
