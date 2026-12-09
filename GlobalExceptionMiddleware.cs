using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace AdoNetDataService.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database error occurred.");
            await WriteErrorResponseAsync(context, HttpStatusCode.InternalServerError,
                ex.Number == 547
                    ? "Operation blocked due to existing related records (foreign key constraint)."
                    : "A database error occurred while processing your request.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled server exception.");
            await WriteErrorResponseAsync(context, HttpStatusCode.InternalServerError,
                "An unexpected error occurred.");
        }
    }

    private static Task WriteErrorResponseAsync(HttpContext context, HttpStatusCode statusCode, string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        var payload = JsonSerializer.Serialize(new { Error = message, StatusCode = (int)statusCode });
        return context.Response.WriteAsync(payload);
    }
}
