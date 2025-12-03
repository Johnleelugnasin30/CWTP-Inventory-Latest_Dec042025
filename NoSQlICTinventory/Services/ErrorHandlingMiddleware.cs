using System.Diagnostics;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Middleware for centralized error handling with correlation IDs.
/// Provides consistent error responses and logging.
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Generate correlation ID for this request
        var correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");
        context.Items["CorrelationId"] = correlationId;
        
        // Add correlation ID to response headers
        context.Response.Headers.Append("X-Correlation-Id", correlationId);

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Unhandled exception. CorrelationId: {CorrelationId}, Path: {Path}, Method: {Method}",
                correlationId, context.Request.Path, context.Request.Method);

            await HandleExceptionAsync(context, ex, correlationId);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception, string correlationId)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = exception switch
        {
            UnauthorizedAccessException => 401,
            ArgumentException => 400,
            InvalidOperationException => 400,
            _ => 500
        };

        // Never log secrets or PII
        var errorMessage = exception is ArgumentException || exception is InvalidOperationException
            ? exception.Message
            : "An error occurred while processing your request.";

        var response = new
        {
            error = errorMessage,
            correlationId = correlationId,
            timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsJsonAsync(response);
    }
}




