using AdoNetDataService.DTOs;
using AdoNetDataService.Models;

namespace AdoNetDataService.Repositories;

public interface IProductRepository
{
    // Disconnected Model (SqlDataAdapter + DataSet)
    Task<IEnumerable<Product>> GetAllDisconnectedAsync();

    // Connected Model (SqlConnection + SqlCommand + SqlDataReader)
    Task<Product?> GetByIdAsync(int id);
    Task<Product> CreateAsync(CreateProductDto dto);
    Task<bool> UpdateAsync(int id, UpdateProductDto dto);
    Task<bool> DeleteAsync(int id);

    // Multi-Table Atomic Transaction
    Task<OrderResult?> PlaceOrderTransactionAsync(CreateOrderDto dto);
}
