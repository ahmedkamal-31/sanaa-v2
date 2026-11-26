using System.Net;
using System.Text.Json;
using Sanaa.Api.Services;

namespace Sanaa.Api.Middleware;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BookingException ex)
        {
            await WriteError(context, ex.Code == "not_found" ? HttpStatusCode.NotFound :
                ex.Code == "forbidden" ? HttpStatusCode.Forbidden : HttpStatusCode.BadRequest, ex.Code, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            await WriteError(context, HttpStatusCode.BadRequest, "invalid_operation", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error on {Path}", context.Request.Path);
            await WriteError(context, HttpStatusCode.InternalServerError, "server_error", "حدث خطأ غير متوقع، حاول مرة أخرى لاحقاً");
        }
    }

    private static async Task WriteError(HttpContext context, HttpStatusCode status, string code, string message)
    {
        if (context.Response.HasStarted) return;
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = new { code, message } }));
    }
}
