using Serilog.Context;

namespace EduHub.Api.Middleware;

/// <summary>
/// Gives every request a correlation id: reuse the one sent by the client (X-Correlation-Id) or create a new one,
/// echo it in the response, and attach it to every log event written while the request is handled.
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";

    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var candidate = ctx.Request.Headers[HeaderName].ToString();
        var id = IsValid(candidate) ? candidate : Guid.NewGuid().ToString("N");

        ctx.Response.Headers[HeaderName] = id;

        using (LogContext.PushProperty("CorrelationId", id))
        {
            await _next(ctx);
        }
    }

    private static bool IsValid(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 64)
            return false;

        foreach (var ch in value)
        {
            var ok = (ch >= 'a' && ch <= 'z')
                  || (ch >= 'A' && ch <= 'Z')
                  || (ch >= '0' && ch <= '9')
                  || ch == '-'
                  || ch == '_';
            if (!ok) return false;
        }

        return true;
    }
}