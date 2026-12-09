using Microsoft.AspNetCore.Mvc;
using AdoNetDataService.DTOs;
using AdoNetDataService.Repositories;

namespace AdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OrdersController : ControllerBase
{
    private readonly IProductRepository _repository;

    public OrdersController(IProductRepository repository)
    {
        _repository = repository;
    }

    // POST: api/orders (Executes Multi-Table Atomic SqlTransaction)
    [HttpPost]
    public async Task<IActionResult> PlaceOrder([FromBody] CreateOrderDto dto)
    {
        var result = await _repository.PlaceOrderTransactionAsync(dto);

        if (result is null)
        {
            return BadRequest(new
            {
                Error = "Order could not be processed. Product does not exist or has insufficient stock."
            });
        }

        return Ok(result);
    }
}
