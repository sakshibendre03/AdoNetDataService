using Microsoft.AspNetCore.Mvc;
using AdoNetDataService.DTOs;
using AdoNetDataService.Repositories;

namespace AdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _repository;

    public ProductsController(IProductRepository repository)
    {
        _repository = repository;
    }

    // GET: api/products (Uses Disconnected DataSet + MemoryCache)
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _repository.GetAllDisconnectedAsync();
        return Ok(products);
    }

    // GET: api/products/5 (Uses Connected Parameterized Query + MemoryCache)
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _repository.GetByIdAsync(id);
        return product is null
            ? NotFound(new { Error = $"Product with ID {id} was not found." })
            : Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        var created = await _repository.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.ProductId }, created);
    }

    // PUT: api/products/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        bool updated = await _repository.UpdateAsync(id, dto);
        return updated
            ? NoContent()
            : NotFound(new { Error = $"Product with ID {id} was not found." });
    }

    // DELETE: api/products/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await _repository.DeleteAsync(id);
        return deleted
            ? NoContent()
            : NotFound(new { Error = $"Product with ID {id} was not found." });
    }
}
