using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Api.Security;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Infrastructure.Context;
using SchoolsNet.Infrastructure.Options;

namespace SchoolsNet.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth");

        group.MapPost("/login", LoginAsync).RequireRateLimiting(AuthRateLimiting.LoginPolicy);
        group.MapPost("/logout", LogoutAsync);
        group.MapGet("/me", MeAsync);
        group.MapPut("/me/theme", UpdateThemeAsync);
        group.MapPost("/invites", CreateInviteAsync).RequireRateLimiting(AuthRateLimiting.InvitePolicy);
        group.MapPost("/invites/accept", AcceptInviteAsync).RequireRateLimiting(AuthRateLimiting.InvitePolicy);
        group.MapGet("/oidc/providers", ListOidcProvidersAsync);
        group.MapGet("/oidc/start", StartOidcAsync).RequireRateLimiting(AuthRateLimiting.LoginPolicy);
        group.MapGet("/oidc/callback", OidcCallbackAsync).RequireRateLimiting(AuthRateLimiting.LoginPolicy);

        return api;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest body,
        LoginHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new LoginCommand(body.Email ?? string.Empty, body.Password ?? string.Empty),
            cancellationToken);

        if (!result.Succeeded || result.Value is null)
        {
            return ApiResults.FromResult(localizer, result);
        }

        ApiResults.SetSessionCookie(
            http.Response,
            result.Value.SessionId,
            result.Value.ExpiresAt,
            http.Request.IsHttps);

        http.Response.Headers[ApiResults.SessionHeaderName] = result.Value.SessionId;
        return Results.Json(result.Value);
    }

    private static async Task<IResult> LogoutAsync(
        LogoutHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var sessionId = http.Items.TryGetValue("SessionId", out var item) && item is string s
            ? s
            : ApiResults.ReadSessionId(http.Request) ?? string.Empty;

        var result = await handler.HandleAsync(new LogoutCommand(sessionId), cancellationToken);
        ApiResults.ClearSessionCookie(http.Response, http.Request.IsHttps);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> MeAsync(
        GetMeHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMeQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateThemeAsync(
        UpdateThemeRequest body,
        UpdatePreferredThemeHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdatePreferredThemeCommand(body.Theme ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateInviteAsync(
        CreateInviteRequest body,
        CreateInviteHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateInviteCommand(body.Email ?? string.Empty, body.RoleName ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> AcceptInviteAsync(
        AcceptInviteRequest body,
        AcceptInviteHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new AcceptInviteCommand(
                body.Token ?? string.Empty,
                body.DisplayName ?? string.Empty,
                body.Password ?? string.Empty,
                body.PreferredLanguage ?? "en"),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListOidcProvidersAsync(
        ListOidcProvidersHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> StartOidcAsync(
        Guid? idpId,
        string? returnPath,
        StartOidcLoginHandler handler,
        IOptions<SchoolsNetOptions> options,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var redirectUri = Combine(options.Value.PublicApiBaseUrl, "/api/v1/auth/oidc/callback");
        var result = await handler.HandleAsync(
            new StartOidcLoginCommand(idpId, redirectUri, returnPath),
            cancellationToken);

        if (!result.Succeeded || result.Value is null)
        {
            return OidcFailureRedirect(http, options.Value, result.ErrorCode);
        }

        return Results.Redirect(result.Value);
    }

    private static async Task<IResult> OidcCallbackAsync(
        string? code,
        string? state,
        CompleteOidcLoginHandler handler,
        IOidcLoginStateStore states,
        ITenantRepository tenants,
        TenantContext tenantContext,
        IOptions<SchoolsNetOptions> options,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(state))
        {
            var loginState = await states.GetAsync(state, cancellationToken);
            if (loginState is not null)
            {
                var tenant = await tenants.GetByIdAsync(loginState.TenantId, cancellationToken);
                if (tenant is null)
                {
                    return OidcFailureRedirect(http, options.Value, AppErrorCodes.TenantNotFound, loginState.TenantSlug);
                }

                tenantContext.TenantId = tenant.Id;
                tenantContext.Slug = tenant.Slug.Value;
                tenantContext.DatabaseName = tenant.DatabaseName;
                tenantContext.DefaultLanguage = tenant.DefaultLanguage;
            }
        }

        var result = await handler.HandleAsync(new CompleteOidcLoginCommand(code, state), cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            return OidcFailureRedirect(http, options.Value, result.ErrorCode, tenantContext.Slug);
        }

        var completed = result.Value;
        ApiResults.SetSessionCookie(
            http.Response,
            completed.Session.SessionId,
            completed.Session.ExpiresAt,
            http.Request.IsHttps);

        var completePath =
            $"/login/oidc/complete?sid={Uri.EscapeDataString(completed.Session.SessionId)}"
            + $"&tenant={Uri.EscapeDataString(completed.TenantSlug)}"
            + $"&returnPath={Uri.EscapeDataString(completed.ReturnPath)}";

        return Results.Redirect(Combine(options.Value.WebsiteBaseUrl, completePath));
    }

    private static IResult OidcFailureRedirect(
        HttpContext http,
        SchoolsNetOptions options,
        string? errorCode,
        string? tenantSlug = null)
    {
        var tenant = tenantSlug
            ?? http.Request.Query["tenant"].FirstOrDefault()
            ?? http.Request.Headers[ApiResults.TenantSlugHeaderName].FirstOrDefault()
            ?? string.Empty;
        var path = "/login?error=oidc";
        if (!string.IsNullOrWhiteSpace(errorCode))
        {
            path += $"&code={Uri.EscapeDataString(errorCode)}";
        }

        if (!string.IsNullOrWhiteSpace(tenant))
        {
            path += $"&tenant={Uri.EscapeDataString(tenant)}";
        }

        return Results.Redirect(Combine(options.WebsiteBaseUrl, path));
    }

    private static string Combine(string baseUrl, string path)
    {
        var trimmed = (baseUrl ?? string.Empty).TrimEnd('/');
        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        return trimmed + path;
    }

    private sealed record LoginRequest(string? Email, string? Password);

    private sealed record UpdateThemeRequest(string? Theme);

    private sealed record CreateInviteRequest(string? Email, string? RoleName);

    private sealed record AcceptInviteRequest(
        string? Token,
        string? DisplayName,
        string? Password,
        string? PreferredLanguage);
}
