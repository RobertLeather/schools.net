using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Api.Security;
using SchoolsNet.Application.Auth;

namespace SchoolsNet.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth");

        group.MapPost("/login", LoginAsync).RequireRateLimiting(AuthRateLimiting.LoginPolicy);
        group.MapPost("/logout", LogoutAsync);
        group.MapGet("/me", MeAsync);
        group.MapPost("/invites", CreateInviteAsync).RequireRateLimiting(AuthRateLimiting.InvitePolicy);
        group.MapPost("/invites/accept", AcceptInviteAsync).RequireRateLimiting(AuthRateLimiting.InvitePolicy);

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

    private sealed record LoginRequest(string? Email, string? Password);

    private sealed record CreateInviteRequest(string? Email, string? RoleName);

    private sealed record AcceptInviteRequest(
        string? Token,
        string? DisplayName,
        string? Password,
        string? PreferredLanguage);
}
