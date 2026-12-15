using System.Net;
using System.Text.Json;
using EmployeeManagement.Domain.Exceptions;

namespace EmployeeManagement.Api.Middleware;

/// <summary>
/// One place that turns an exception into an HTTP response. Without this every controller
/// would need its own try/catch, and an unhandled error would leak a stack trace to the caller.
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
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, "Resource not found"),
            ConflictException => (HttpStatusCode.Conflict, "Conflict"),
            BusinessRuleException => (HttpStatusCode.BadRequest, "Request rejected"),
            AuthenticationException => (HttpStatusCode.Unauthorized, "Authentication failed"),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred")
        };

        if (status == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception on {Path}", context.Request.Path);
        else
            _logger.LogInformation("Handled {Type} on {Path}: {Message}",
                exception.GetType().Name, context.Request.Path, exception.Message);

        var problem = new
        {
            type = $"https://httpstatuses.io/{(int)status}",
            title,
            status = (int)status,
            // Internal errors return a generic message: details go to the log, not to the client.
            detail = status == HttpStatusCode.InternalServerError
                ? "The request could not be completed. Please contact support with the trace identifier."
                : exception.Message,
            traceId = context.TraceIdentifier,
            instance = context.Request.Path.Value
        };

        context.Response.Clear();
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
