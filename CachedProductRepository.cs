using Microsoft.Extensions.Caching.Memory;
using AdoNetDataService.DTOs;
using AdoNetDataService.Models;

namespace AdoNetDataService.Repositories;

public class CachedProductRepository : IProductRepository
{
    private readonly IProductRepository _innerRepository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;

    private const string AllProductsKey = "products:all";
    private static string ProductByIdKey(int id) => $"products:{id}";

    public CachedProductRepository(
        IProductRepository innerRepository,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _innerRepository = innerRepository;
        _cache = cache;
        int seconds = configuration.GetValue<int>("CacheSettings:ExpirationSeconds", 60);
        _cacheDuration = TimeSpan.FromSeconds(seconds);
    }

    public async Task<IEnumerable<Product>> GetAllDisconnectedAsync()
    {
        return await _cache.GetOrCreateAsync(AllProductsKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _cacheDuration;
            return await _innerRepository.GetAllDisconnectedAsync();
        }) ?? Enumerable.Empty<Product>();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _cache.GetOrCreateAsync(ProductByIdKey(id), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _cacheDuration;
            return await _innerRepository.GetByIdAsync(id);
        });
    }

    public async Task<Product> CreateAsync(CreateProductDto dto)
    {
        var created = await _innerRepository.CreateAsync(dto);
        _cache.Remove(AllProductsKey);
        return created;
    }

    public async Task<bool> UpdateAsync(int id, UpdateProductDto dto)
    {
        bool updated = await _innerRepository.UpdateAsync(id, dto);
        if (updated)
        {
            _cache.Remove(AllProductsKey);
            _cache.Remove(ProductByIdKey(id));
        }
        return updated;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        bool deleted = await _innerRepository.DeleteAsync(id);
        if (deleted)
        {
            _cache.Remove(AllProductsKey);
            _cache.Remove(ProductByIdKey(id));
        }
        return deleted;
    }

    public async Task<OrderResult?> PlaceOrderTransactionAsync(CreateOrderDto dto)
    {
        var result = await _innerRepository.PlaceOrderTransactionAsync(dto);
        if (result != null)
        {
            // Stock changed -> invalidate both catalog and product item caches
            _cache.Remove(AllProductsKey);
            _cache.Remove(ProductByIdKey(dto.ProductId));
        }
        return result;
    }
}