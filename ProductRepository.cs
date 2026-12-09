using System.Data;
using Microsoft.Data.SqlClient;
using AdoNetDataService.DTOs;
using AdoNetDataService.Models;

namespace AdoNetDataService.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
    }

    public async Task<IEnumerable<Product>> GetAllDisconnectedAsync()
    {
        return await Task.Run(() =>
        {
            const string sql = @"
                SELECT ProductId, Name, Category, Price, StockQuantity, UpdatedAt 
                FROM Products 
                ORDER BY Name ASC;";

            using var connection = new SqlConnection(_connectionString);
            using var adapter = new SqlDataAdapter(sql, connection);
            using var dataSet = new DataSet();

            adapter.Fill(dataSet, "Products");

            var products = new List<Product>();
            DataTable? table = dataSet.Tables["Products"];

            if (table != null)
            {
                foreach (DataRow row in table.Rows)
                {
                    products.Add(new Product
                    {
                        ProductId = row.Field<int>("ProductId"),
                        Name = row.Field<string>("Name") ?? string.Empty,
                        Category = row.Field<string>("Category") ?? string.Empty,
                        Price = row.Field<decimal>("Price"),
                        StockQuantity = row.Field<int>("StockQuantity"),
                        UpdatedAt = row.Field<DateTime>("UpdatedAt")
                    });
                }
            }

            return products;
        });
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT ProductId, Name, Category, Price, StockQuantity, UpdatedAt 
            FROM Products 
            WHERE ProductId = @ProductId;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);

        if (!await reader.ReadAsync())
            return null;

        return new Product
        {
            ProductId = reader.GetInt32(0),
            Name = reader.GetString(1),
            Category = reader.GetString(2),
            Price = reader.GetDecimal(3),
            StockQuantity = reader.GetInt32(4),
            UpdatedAt = reader.GetDateTime(5)
        };
    }

    public async Task<Product> CreateAsync(CreateProductDto dto)
    {
        const string sql = @"
            INSERT INTO Products (Name, Category, Price, StockQuantity, UpdatedAt)
            OUTPUT INSERTED.ProductId, INSERTED.UpdatedAt
            VALUES (@Name, @Category, @Price, @StockQuantity, GETUTCDATE());";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = dto.Name;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value = dto.Category;
        var priceParam = command.Parameters.Add("@Price", SqlDbType.Decimal);
        priceParam.Precision = 18;
        priceParam.Scale = 2;
        priceParam.Value = dto.Price;
        command.Parameters.Add("@StockQuantity", SqlDbType.Int).Value = dto.StockQuantity;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return new Product
        {
            ProductId = reader.GetInt32(0),
            Name = dto.Name,
            Category = dto.Category,
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            UpdatedAt = reader.GetDateTime(1)
        };
    }

    public async Task<bool> UpdateAsync(int id, UpdateProductDto dto)
    {
        const string sql = @"
            UPDATE Products
            SET Name = @Name,
                Category = @Category,
                Price = @Price,
                StockQuantity = @StockQuantity,
                UpdatedAt = GETUTCDATE()
            WHERE ProductId = @ProductId;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = dto.Name;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value = dto.Category;
        var priceParam = command.Parameters.Add("@Price", SqlDbType.Decimal);
        priceParam.Precision = 18;
        priceParam.Scale = 2;
        priceParam.Value = dto.Price;
        command.Parameters.Add("@StockQuantity", SqlDbType.Int).Value = dto.StockQuantity;

        await connection.OpenAsync();
        int rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Products WHERE ProductId = @ProductId;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        int rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<OrderResult?> PlaceOrderTransactionAsync(CreateOrderDto dto)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted);

        try
        {
            const string checkStockSql = @"
                SELECT Price, StockQuantity 
                FROM Products WITH (UPDLOCK, ROWLOCK)
                WHERE ProductId = @ProductId;";

            decimal unitPrice;
            int currentStock;

            await using (var checkCmd = new SqlCommand(checkStockSql, connection, transaction))
            {
                checkCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = dto.ProductId;
                await using var reader = await checkCmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    await transaction.RollbackAsync();
                    return null;
                }

                unitPrice = reader.GetDecimal(0);
                currentStock = reader.GetInt32(1);
            }

            if (currentStock < dto.Quantity)
            {
                await transaction.RollbackAsync();
                return null;
            }

            const string deductStockSql = @"
                UPDATE Products 
                SET StockQuantity = StockQuantity - @Quantity, UpdatedAt = GETUTCDATE()
                WHERE ProductId = @ProductId;";

            await using (var updateCmd = new SqlCommand(deductStockSql, connection, transaction))
            {
                updateCmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = dto.Quantity;
                updateCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = dto.ProductId;
                await updateCmd.ExecuteNonQueryAsync();
            }

            decimal totalAmount = unitPrice * dto.Quantity;
            const string insertOrderSql = @"
                INSERT INTO Orders (ProductId, Quantity, TotalAmount, OrderDate)
                OUTPUT INSERTED.OrderId, INSERTED.OrderDate
                VALUES (@ProductId, @Quantity, @TotalAmount, GETUTCDATE());";

            int orderId;
            DateTime orderDate;

            await using (var orderCmd = new SqlCommand(insertOrderSql, connection, transaction))
            {
                orderCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = dto.ProductId;
                orderCmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = dto.Quantity;
                var totalParam = orderCmd.Parameters.Add("@TotalAmount", SqlDbType.Decimal);
                totalParam.Precision = 18;
                totalParam.Scale = 2;
                totalParam.Value = totalAmount;

                await using var reader = await orderCmd.ExecuteReaderAsync();
                await reader.ReadAsync();
                orderId = reader.GetInt32(0);
                orderDate = reader.GetDateTime(1);
            }

            const string logSql = @"
                INSERT INTO InventoryLogs (ProductId, ChangeAmount, Reason)
                VALUES (@ProductId, @ChangeAmount, @Reason);";

            await using (var logCmd = new SqlCommand(logSql, connection, transaction))
            {
                logCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = dto.ProductId;
                logCmd.Parameters.Add("@ChangeAmount", SqlDbType.Int).Value = -dto.Quantity;
                logCmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 200).Value = $"Order #{orderId} placed";
                await logCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            return new OrderResult
            {
                OrderId = orderId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                TotalAmount = totalAmount,
                OrderDate = orderDate
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
