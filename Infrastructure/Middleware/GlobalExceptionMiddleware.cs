using System.Text.Json;
using Serilog;

namespace WebApplication1.Infrastructure.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public GlobalExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        Log.Error(exception, "An unhandled exception occurred: {ExceptionMessage}", exception.Message);

        context.Response.ContentType = "application/json";

        var response = new
        {
            error = GetErrorMessage(exception),
            timestamp = DateTime.UtcNow
        };

        context.Response.StatusCode = GetStatusCode(exception);

        return context.Response.WriteAsJsonAsync(response);
    }

    private static int GetStatusCode(Exception exception) =>
        exception switch
        {
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            InvalidOperationException => StatusCodes.Status400BadRequest,
            ArgumentException => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status500InternalServerError
        };

    private static string GetErrorMessage(Exception exception) =>
        exception switch
        {
            UnauthorizedAccessException => "Unauthorized access.",
            KeyNotFoundException => "Resource not found.",
            InvalidOperationException => exception.Message,
            ArgumentException => exception.Message,
            _ => "An unexpected error occurred. Please try again later."
        };
}
