using Bridge.Application.Exceptions;
using System.Text.Json;

namespace Bridge.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (AppException ex)
        {
            _logger.LogWarning(ex, "Application error: {Message}", ex.Message);
            context.Response.StatusCode = ex.StatusCode;
            context.Response.ContentType = "application/json";
            var response = JsonSerializer.Serialize(new
            {
                error = ex.Message,
                statusCode = ex.StatusCode
            });
            await context.Response.WriteAsync(response);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Request was cancelled");
            context.Response.StatusCode = 499; // Client Closed Request
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            var response = JsonSerializer.Serialize(new
            {
                error = "An internal server error occurred.",
                statusCode = 500
            });
            await context.Response.WriteAsync(response);
        }
    }
}
