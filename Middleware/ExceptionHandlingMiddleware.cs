using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MyApi.Middleware;

/// <summary>
/// Global exception handler — catches ALL unhandled exceptions.
/// 
/// Without this, if any code throws an unexpected error, the client gets
/// a raw 500 error with potentially sensitive stack trace info.
/// 
/// With this, every error returns a clean JSON response:
/// { "success": false, "message": "...", "statusCode": 500 }
/// </summary>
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
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message) = exception switch
        {
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Invalid credentials."),
            KeyNotFoundException => (HttpStatusCode.NotFound, "Resource not found."),
            InvalidOperationException e => (HttpStatusCode.BadRequest, e.Message),
            ArgumentException e => (HttpStatusCode.BadRequest, e.Message),
            DbUpdateException { InnerException: PostgresException pg } => MapPostgresException(pg),
            PostgresException pg => MapPostgresException(pg),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred. Please try again later.")
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            success = false,
            message,
            statusCode = (int)statusCode
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }

    private static (HttpStatusCode, string) MapPostgresException(PostgresException pg) => pg.SqlState switch
    {
        "23505" => (HttpStatusCode.Conflict, "A record with the same unique value already exists."),
        "23503" => (HttpStatusCode.BadRequest, "Referenced record does not exist or cannot be removed while referenced."),
        "23514" => (HttpStatusCode.BadRequest, "One or more values violate database validation constraints."),
        "P0001" => (HttpStatusCode.BadRequest, "The operation violates a business integrity rule."),
        "42501" => (HttpStatusCode.Forbidden, "You do not have permission to perform this action."),
        _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred. Please try again later.")
    };
}

