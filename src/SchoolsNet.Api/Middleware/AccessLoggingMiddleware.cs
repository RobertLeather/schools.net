using System.Diagnostics;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Middleware;

/// <summary>SEC-07: access log of method, path, status, tenant, and user id (no bodies or secrets).</summary>
public sealed class AccessLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AccessLoggingMiddleware> _logger;

    public AccessLoggingMiddleware(RequestDelegate next, ILogger<AccessLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, TenantContext tenant, UserContext user)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await _next(context);
        }
        finally
        {
            var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _logger.LogInformation(
                "HTTP {Method} {Path} {StatusCode} tenant={Tenant} user={UserId} {ElapsedMs}ms",
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                tenant.Slug ?? "-",
                user.UserId?.ToString("D") ?? "-",
                (int)elapsedMs);
        }
    }
}
