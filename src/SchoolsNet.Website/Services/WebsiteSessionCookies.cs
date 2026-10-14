using SchoolsNet.Application.Auth;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Website.Services;

/// <summary>
/// Website-origin cookies for the Redis session id and tenant slug.
/// The API also sets <c>schoolsnet.sid</c>, but that cookie is host-only on the API
/// origin (port 8080) and never reaches the Blazor app (port 8081). Interactive
/// Server circuits are scoped, so these cookies are what survive language
/// force-load, refresh, and reconnect.
/// </summary>
public static class WebsiteSessionCookies
{
    public const string SessionCookieName = "schoolsnet.sid";
    public const string TenantCookieName = "schoolsnet.tenant";
    public const string PersistPathBase = "/session";
    public const string ClearPathBase = "/session/clear";

    public sealed record Snapshot(string SessionId, string? TenantSlug);

    public static string PersistPath(
        string sessionId,
        string tenantSlug,
        string redirectUri,
        string? culture = null,
        DateTimeOffset? expiresAt = null,
        string? theme = null)
    {
        var path =
            $"{PersistPathBase}?sid={Uri.EscapeDataString(sessionId)}"
            + $"&tenant={Uri.EscapeDataString(tenantSlug)}"
            + $"&redirectUri={Uri.EscapeDataString(SafeLocalPath(redirectUri, "/mis"))}";

        if (!string.IsNullOrWhiteSpace(culture))
        {
            path += $"&culture={Uri.EscapeDataString(culture.Trim())}";
        }

        if (!string.IsNullOrWhiteSpace(theme))
        {
            path += $"&theme={Uri.EscapeDataString(theme.Trim().ToLowerInvariant())}";
        }

        var expires = expiresAt ?? DateTimeOffset.UtcNow.Add(LoginHandler.SessionLifetime);
        path += $"&exp={expires.ToUnixTimeSeconds()}";
        return path;
    }

    public static string ClearPath(string? redirectUri = "/") =>
        $"{ClearPathBase}?redirectUri={Uri.EscapeDataString(SafeLocalPath(redirectUri, "/"))}";

    public static void Write(
        HttpResponse response,
        string sessionId,
        string tenantSlug,
        DateTimeOffset expiresAt,
        bool secure)
    {
        var options = CreateCookieOptions(secure, expiresAt);
        response.Cookies.Append(SessionCookieName, sessionId, options);
        response.Cookies.Append(TenantCookieName, tenantSlug, options);
    }

    public static void Clear(HttpResponse response, bool secure)
    {
        var options = CreateCookieOptions(secure, DateTimeOffset.UnixEpoch);
        response.Cookies.Delete(SessionCookieName, options);
        response.Cookies.Delete(TenantCookieName, options);
    }

    public static Snapshot? Read(HttpRequest? request)
    {
        if (request is null)
        {
            return null;
        }

        if (!request.Cookies.TryGetValue(SessionCookieName, out var sessionId)
            || !IsValidSessionId(sessionId))
        {
            return null;
        }

        string? tenant = null;
        if (request.Cookies.TryGetValue(TenantCookieName, out var tenantRaw)
            && TryNormaliseTenant(tenantRaw, out var slug))
        {
            tenant = slug;
        }

        return new Snapshot(sessionId.Trim(), tenant);
    }

    public static bool IsValidSessionId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return false;
        }

        var value = sessionId.Trim();
        if (value.Length is < 32 or > 128)
        {
            return false;
        }

        return value.All(c => char.IsAsciiHexDigit(c));
    }

    public static bool TryNormaliseTenant(string? raw, out string slug)
    {
        slug = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        try
        {
            slug = TenantSlug.Create(raw).Value;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static DateTimeOffset ParseExpiry(string? exp)
    {
        var fallback = DateTimeOffset.UtcNow.Add(LoginHandler.SessionLifetime);
        if (!long.TryParse(exp, out var unix) || unix <= 0)
        {
            return fallback;
        }

        try
        {
            var parsed = DateTimeOffset.FromUnixTimeSeconds(unix);
            if (parsed <= DateTimeOffset.UtcNow)
            {
                return fallback;
            }

            var max = DateTimeOffset.UtcNow.AddHours(24);
            return parsed > max ? max : parsed;
        }
        catch (ArgumentOutOfRangeException)
        {
            return fallback;
        }
    }

    public static string SafeLocalPath(string? redirectUri, string fallback)
    {
        if (string.IsNullOrWhiteSpace(redirectUri))
        {
            return fallback;
        }

        var target = redirectUri.Trim();
        if (!target.StartsWith('/') || target.StartsWith("//") || target.Contains('\\'))
        {
            return fallback;
        }

        return target;
    }

    private static CookieOptions CreateCookieOptions(bool secure, DateTimeOffset expiresAt) => new()
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = SameSiteMode.Lax,
        Expires = expiresAt.UtcDateTime,
        Path = "/",
        IsEssential = true
    };
}
