using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPortfolio.Api.DTOs.Stock;
using StockPortfolio.Api.Helpers;
using StockPortfolio.Api.Interfaces;
using StockPortfolio.Api.Mappers;
using StockPortfolio.Api.Middleware;

namespace StockPortfolio.Api.Controllers
{
    [Route("api/stock")]
    [ApiController]
    [Authorize]
    public class StockController : ControllerBase
    {
        private readonly IStockRepository _stockRepository;
        public StockController(IStockRepository stockRepository)
        {
            _stockRepository = stockRepository;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllStocks([FromQuery]QueryObject query)
        {
            if(!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var stocks = await _stockRepository.GetAllStocksAsync(query);
            var stockDtos = stocks.Select(s => s.ToStockDto());
            return Ok(stockDtos);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetStockById([FromRoute] int id)
        {
            var stock = await _stockRepository.GetStockByIdAsync(id);
            if (stock == null)
            {
                return NotFound();
            }
            return Ok(stock.ToStockDto());
        }

        [HttpPost]
        [Idempotent]
        public async Task<IActionResult> CreateStock([FromBody] CreateStockRequestDto stockDto)
        {
            var createdStock = await _stockRepository.CreateStockAsync(stockDto);
            return CreatedAtAction(nameof(GetStockById), new { id = createdStock.Id }, createdStock.ToStockDto());
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateStock([FromRoute] int id, [FromBody] UpdateStockRequestDto updateDto)
        {
            var stockModel = await _stockRepository.UpdateStockAsync(id, updateDto);
            if (stockModel == null)
            {
                return NotFound();
            }
            return Ok(stockModel.ToStockDto());
        }


        [HttpPatch("{id:int}")]
        public async Task<IActionResult> PatchStock([FromRoute] int id, [FromBody] PatchUpdateStockDto patchUpdateDto)
        {
            var stockModel = await _stockRepository.PatchStockAsync(id, patchUpdateDto);
            if (stockModel == null)
            {
                return NotFound();
            }
            return Ok(stockModel.ToStockDto());
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteStock([FromRoute] int id)
        {
            var result = await _stockRepository.DeleteStockAsync(id);
            if (result == DeleteStockResult.NotFound)
            {
                return NotFound();
            }
            if (result == DeleteStockResult.HasComments)
            {
                return BadRequest("Stock cannot be deleted because it has comments. Delete its comments first.");
            }
            return NoContent();
        }



    }
}
