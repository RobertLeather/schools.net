using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Common;

namespace SchoolsNet.Api.Http;

public sealed record ApiErrorBody(string Code, string Message);

public sealed record ApiErrorResponse(ApiErrorBody Error);

public static class ApiResults
{
    public const string SessionCookieName = "schoolsnet.sid";
    public const string SessionHeaderName = "X-Session-Id";
    public const string TenantSlugHeaderName = "X-Tenant-Slug";

    public static IResult FromFailure(
        IStringLocalizer<ApiMessages> localizer,
        string errorCode,
        int statusCode)
    {
        var localized = localizer[errorCode];
        var message = localized.ResourceNotFound || string.IsNullOrWhiteSpace(localized.Value)
            ? errorCode
            : localized.Value;

        return Results.Json(
            new ApiErrorResponse(new ApiErrorBody(errorCode, message)),
            statusCode: statusCode);
    }

    public static IResult FromResult(
        IStringLocalizer<ApiMessages> localizer,
        Result result)
    {
        if (result.Succeeded)
        {
            return Results.NoContent();
        }

        return FromFailure(localizer, result.ErrorCode ?? AppErrorCodes.ValidationFailed, MapStatus(result.ErrorCode));
    }

    public static IResult FromResult<T>(
        IStringLocalizer<ApiMessages> localizer,
        Result<T> result,
        int successStatus = StatusCodes.Status200OK)
    {
        if (result.Succeeded)
        {
            return Results.Json(result.Value, statusCode: successStatus);
        }

        return FromFailure(localizer, result.ErrorCode ?? AppErrorCodes.ValidationFailed, MapStatus(result.ErrorCode));
    }

    public static int MapStatus(string? errorCode) => errorCode switch
    {
        AppErrorCodes.Unauthorized or AppErrorCodes.SessionInvalid or AppErrorCodes.InvalidCredentials
            or AppErrorCodes.OidcInvalidState or AppErrorCodes.OidcFailed =>
            StatusCodes.Status401Unauthorized,
        AppErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
        AppErrorCodes.NotFound or AppErrorCodes.TenantNotFound => StatusCodes.Status404NotFound,
        AppErrorCodes.TenantExists or AppErrorCodes.Conflict => StatusCodes.Status409Conflict,
        AppErrorCodes.AccountLocked => StatusCodes.Status423Locked,
        AppErrorCodes.RateLimited => StatusCodes.Status429TooManyRequests,
        AppErrorCodes.TenantNotResolved => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status400BadRequest
    };

    public static void SetSessionCookie(HttpResponse response, string sessionId, DateTimeOffset expiresAt, bool isHttps)
    {
        response.Cookies.Append(
            SessionCookieName,
            sessionId,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = isHttps,
                SameSite = SameSiteMode.Lax,
                Expires = expiresAt.UtcDateTime,
                Path = "/",
                IsEssential = true
            });
    }

    public static void ClearSessionCookie(HttpResponse response, bool isHttps)
    {
        response.Cookies.Delete(
            SessionCookieName,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = isHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
    }

    public static string? ReadSessionId(HttpRequest request)
    {
        if (request.Headers.TryGetValue(SessionHeaderName, out var headerValues))
        {
            var header = headerValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                return header.Trim();
            }
        }

        if (request.Cookies.TryGetValue(SessionCookieName, out var cookie)
            && !string.IsNullOrWhiteSpace(cookie))
        {
            return cookie.Trim();
        }

        return null;
    }
}
