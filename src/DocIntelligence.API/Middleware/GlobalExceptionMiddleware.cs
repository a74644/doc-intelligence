using System.Net;
using System.Text.Json;

namespace DocIntelligence.API.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (KeyNotFoundException ex)
        {
            await WriteErrorResponse(context, HttpStatusCode.NotFound, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            await WriteErrorResponse(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            // Log full exception chain (outer + all inner exceptions)
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}: {Message}",
                context.Request.Method, context.Request.Path, BuildMessageChain(ex));

            // In Development, surface the real error message + inner exception so it's
            // visible in the API response without needing to grep through container logs.
            var detail = _env.IsDevelopment()
                ? BuildMessageChain(ex)
                : "An unexpected error occurred.";

            await WriteErrorResponse(context, HttpStatusCode.InternalServerError, detail);
        }
    }

    /// Walks the InnerException chain and joins all messages for easy diagnosis.
    private static string BuildMessageChain(Exception ex)
    {
        var messages = new List<string>();
        for (var e = ex; e != null; e = e.InnerException)
            messages.Add($"[{e.GetType().Name}] {e.Message}");
        return string.Join(" --> ", messages);
    }

    private static Task WriteErrorResponse(HttpContext ctx, HttpStatusCode code, string message)
    {
        ctx.Response.StatusCode = (int)code;
        ctx.Response.ContentType = "application/json";
        var body = JsonSerializer.Serialize(new { error = message, statusCode = (int)code });
        return ctx.Response.WriteAsync(body);
    }
}
