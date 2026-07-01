using System.Net;
using System.Text.Json;
using FluentValidation;

namespace QrScanner.Api.Middleware;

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
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                "Validation failed",
                string.Join("; ", validationEx.Errors.Select(e => e.ErrorMessage))),
            UnauthorizedAccessException unauthorizedEx => (
                HttpStatusCode.Unauthorized,
                "Unauthorized",
                unauthorizedEx.Message),
            KeyNotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                "Not found",
                notFoundEx.Message),
            InvalidOperationException invalidOpEx => (
                HttpStatusCode.Conflict,
                "Invalid operation",
                invalidOpEx.Message),
            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred",
                exception.Message)
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception");
        }

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;

        var problem = new
        {
            type = $"https://httpstatuses.com/{(int)statusCode}",
            title,
            status = (int)statusCode,
            detail,
            instance = context.Request.Path.Value
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
