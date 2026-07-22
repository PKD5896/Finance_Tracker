using System.Net;
using System.Text.Json;
using FinanceTracker.Application.Services;

namespace FinanceTracker.API.Middleware;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (status, title, code) = ex switch
        {
            SessionAlreadyActiveException => (HttpStatusCode.Conflict, "Session already active", "session-active"),
            KeyNotFoundException          => (HttpStatusCode.NotFound, "Resource not found", (string?)null),
            UnauthorizedAccessException   => (HttpStatusCode.Unauthorized, "Unauthorized", (string?)null),
            InvalidOperationException     => (HttpStatusCode.Conflict, ex.Message, (string?)null),
            _                             => (HttpStatusCode.InternalServerError, "An unexpected error occurred", (string?)null)
        };

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)status;

        var problem = new
        {
            type = $"https://httpstatuses.io/{(int)status}",
            title,
            status = (int)status,
            detail = ex.Message,
            code
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
