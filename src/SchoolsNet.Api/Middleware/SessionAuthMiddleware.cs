using SchoolsNet.Api.Http;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Middleware;

public sealed class SessionAuthMiddleware
{
    private readonly RequestDelegate _next;

    public SessionAuthMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        UserContext userContext,
        TenantContext tenantContext,
        IServiceProvider services)
    {
        var sessions = services.GetService<ISessionStore>();
        if (sessions is null)
        {
            await _next(context);
            return;
        }

        var sessionId = ApiResults.ReadSessionId(context.Request);
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            var session = await sessions.GetAsync(sessionId, context.RequestAborted);
            // SEC-01: session is bound to a tenant; never apply school A's session under school B's DB.
            if (session is not null
                && session.ExpiresAt > DateTimeOffset.UtcNow
                && tenantContext.IsResolved
                && tenantContext.TenantId == session.TenantId)
            {
                userContext.UserId = session.UserId;
                userContext.Email = session.Email;
                userContext.DisplayName = session.DisplayName;
                userContext.PreferredLanguage = session.PreferredLanguage;
                userContext.SetRoles(session.Roles);
                context.Items["SessionId"] = session.SessionId;
            }
        }

        await _next(context);
    }
}
