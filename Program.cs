using Microsoft.Extensions.Caching.Memory;
using AdoNetDataService.Middleware;
using AdoNetDataService.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();

builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<IProductRepository>(provider =>
{
    var innerRepo = provider.GetRequiredService<ProductRepository>();
    var cache = provider.GetRequiredService<IMemoryCache>();
    var config = provider.GetRequiredService<IConfiguration>();
    return new CachedProductRepository(innerRepo, cache, config);
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
