using Microsoft.AspNetCore.Http;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public class WebsiteSessionCookiesTests
{
    private const string Sid = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void PersistPath_encodes_session_tenant_and_redirect()
    {
        var expires = DateTimeOffset.UnixEpoch.AddSeconds(1_700_000_000);
        var path = WebsiteSessionCookies.PersistPath(Sid, "oak", "/mis/pupils", "cy", expires, "dark");

        Assert.StartsWith("/session?", path);
        Assert.Contains($"sid={Sid}", path);
        Assert.Contains("tenant=oak", path);
        Assert.Contains("redirectUri=%2Fmis%2Fpupils", path);
        Assert.Contains("culture=cy", path);
        Assert.Contains("theme=dark", path);
        Assert.Contains("exp=1700000000", path);
    }

    [Fact]
    public void SafeLocalPath_rejects_open_redirects()
    {
        Assert.Equal("/mis", WebsiteSessionCookies.SafeLocalPath("//evil.example", "/mis"));
        Assert.Equal("/mis", WebsiteSessionCookies.SafeLocalPath("https://evil.example", "/mis"));
        Assert.Equal("/mis", WebsiteSessionCookies.SafeLocalPath(@"\evil", "/mis"));
        Assert.Equal("/mis", WebsiteSessionCookies.SafeLocalPath("  ", "/mis"));
        Assert.Equal("/mis/meals", WebsiteSessionCookies.SafeLocalPath("/mis/meals", "/mis"));
    }

    [Fact]
    public void Write_and_Read_round_trip_http_only_cookies()
    {
        var http = new DefaultHttpContext();
        var expires = DateTimeOffset.UtcNow.AddHours(8);
        WebsiteSessionCookies.Write(http.Response, Sid, "oak", expires, secure: false);

        var setCookie = http.Response.Headers.SetCookie.ToString();
        Assert.Contains(WebsiteSessionCookies.SessionCookieName, setCookie);
        Assert.Contains(WebsiteSessionCookies.TenantCookieName, setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);

        http.Request.Headers.Cookie =
            $"{WebsiteSessionCookies.SessionCookieName}={Sid}; {WebsiteSessionCookies.TenantCookieName}=oak";
        var snapshot = WebsiteSessionCookies.Read(http.Request);

        Assert.NotNull(snapshot);
        Assert.Equal(Sid, snapshot.SessionId);
        Assert.Equal("oak", snapshot.TenantSlug);
    }

    [Fact]
    public void Read_rejects_malformed_session_id()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie =
            $"{WebsiteSessionCookies.SessionCookieName}=not-a-session; {WebsiteSessionCookies.TenantCookieName}=oak";

        Assert.Null(WebsiteSessionCookies.Read(http.Request));
    }

    [Fact]
    public void Clear_deletes_session_and_tenant_cookies()
    {
        var http = new DefaultHttpContext();
        WebsiteSessionCookies.Clear(http.Response, secure: false);
        var setCookie = http.Response.Headers.SetCookie.ToString();

        Assert.Contains(WebsiteSessionCookies.SessionCookieName, setCookie);
        Assert.Contains(WebsiteSessionCookies.TenantCookieName, setCookie);
        Assert.Contains("expires=", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseExpiry_caps_at_twenty_four_hours()
    {
        var far = DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeSeconds().ToString();
        var parsed = WebsiteSessionCookies.ParseExpiry(far);

        Assert.True(parsed <= DateTimeOffset.UtcNow.AddHours(24).AddMinutes(1));
        Assert.True(parsed > DateTimeOffset.UtcNow.AddHours(23));
    }

    [Fact]
    public void IsValidSessionId_accepts_hex_from_redis()
    {
        Assert.True(WebsiteSessionCookies.IsValidSessionId(Sid));
        Assert.False(WebsiteSessionCookies.IsValidSessionId("short"));
        Assert.False(WebsiteSessionCookies.IsValidSessionId(null));
        Assert.False(WebsiteSessionCookies.IsValidSessionId("xyz"));
    }
}
