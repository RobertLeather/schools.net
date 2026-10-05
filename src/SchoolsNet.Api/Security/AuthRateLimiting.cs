using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Common;

namespace SchoolsNet.Api.Security;

/// <summary>SEC-04: fixed-window limits for login and invite endpoints.</summary>
public static class AuthRateLimiting
{
    public const string LoginPolicy = "auth-login";
    public const string InvitePolicy = "auth-invite";

    public const int LoginPermitLimit = 5;
    public const int InvitePermitLimit = 10;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static string PartitionKey(HttpContext http)
    {
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var tenant = http.Request.Headers[ApiResults.TenantSlugHeaderName].FirstOrDefault()
            ?? http.Request.Query["tenant"].FirstOrDefault()
            ?? "-";
        return $"{ip}:{tenant.Trim().ToLowerInvariant()}";
    }

    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                var http = context.HttpContext;
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                var localizer = http.RequestServices.GetService<IStringLocalizer<ApiMessages>>();
                var message = localizer is null
                    ? "Too many requests. Try again later."
                    : localizer[AppErrorCodes.RateLimited].Value;
                await http.Response.WriteAsJsonAsync(
                    new ApiErrorResponse(new ApiErrorBody(AppErrorCodes.RateLimited, message)),
                    cancellationToken);
            };

            options.AddPolicy(LoginPolicy, http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(http),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = LoginPermitLimit,
                        Window = Window,
                        QueueLimit = 0
                    }));

            options.AddPolicy(InvitePolicy, http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(http),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = InvitePermitLimit,
                        Window = Window,
                        QueueLimit = 0
                    }));
        });

        return services;
    }
}
