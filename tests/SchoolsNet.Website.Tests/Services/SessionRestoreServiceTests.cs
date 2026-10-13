using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.AspNetCore.Http;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public class SessionRestoreServiceTests
{
    private const string Sid = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void RestoreFromCookies_copies_sid_and_tenant_into_session()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie =
            $"{WebsiteSessionCookies.SessionCookieName}={Sid}; {WebsiteSessionCookies.TenantCookieName}=oak";
        var session = new SessionState();
        var restore = CreateService(session, http, new StubMeHandler(HttpStatusCode.OK));

        restore.RestoreFromCookies();

        Assert.True(session.IsAuthenticated);
        Assert.Equal(Sid, session.SessionId);
        Assert.Equal("oak", session.TenantSlug);
    }

    [Fact]
    public async Task HydrateAsync_fills_profile_from_me()
    {
        var session = new SessionState { SessionId = Sid, TenantSlug = "oak" };
        var restore = CreateService(session, new DefaultHttpContext(), new StubMeHandler(HttpStatusCode.OK));

        await restore.HydrateAsync();

        Assert.True(session.IsAuthenticated);
        Assert.Equal("admin@oak.schools.local", session.Email);
        Assert.Equal("Ada Admin", session.DisplayName);
        Assert.Contains("headteacher", session.Roles);
        Assert.Equal("dark", session.Theme);
    }

    [Fact]
    public async Task HydrateAsync_clears_session_when_me_rejects()
    {
        var session = new SessionState { SessionId = Sid, TenantSlug = "oak", Email = "stale" };
        var restore = CreateService(session, new DefaultHttpContext(), new StubMeHandler(HttpStatusCode.Unauthorized));

        await restore.HydrateAsync();

        Assert.False(session.IsAuthenticated);
        Assert.Null(session.SessionId);
        Assert.Equal("oak", session.TenantSlug);
        Assert.Null(session.Email);
    }

    [Fact]
    public void Capture_round_trips_authenticated_snapshot()
    {
        var session = new SessionState();
        session.ApplyLogin(Sid, "oak", "a@b.c", "Ada", ["teacher"]);
        var restore = CreateService(session, new DefaultHttpContext(), new StubMeHandler(HttpStatusCode.OK));

        var snapshot = restore.Capture();
        var next = new SessionState();
        var nextRestore = CreateService(next, new DefaultHttpContext(), new StubMeHandler(HttpStatusCode.OK));
        nextRestore.RestoreFrom(snapshot!);

        Assert.Equal(Sid, next.SessionId);
        Assert.Equal("oak", next.TenantSlug);
        Assert.Equal("Ada", next.DisplayName);
        Assert.Equal("a@b.c", next.Email);
        Assert.Equal(["teacher"], next.Roles);
    }

    private static SessionRestoreService CreateService(
        SessionState session,
        HttpContext http,
        HttpMessageHandler handler)
    {
        var accessor = new HttpContextAccessor { HttpContext = http };
        var client = new ApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8080/") }, session);
        var theme = new ThemeService(session, accessor);
        return new SessionRestoreService(session, accessor, client, theme);
    }

    private sealed class StubMeHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;

        public StubMeHandler(HttpStatusCode status) => _status = status;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (_status != HttpStatusCode.OK)
            {
                return Task.FromResult(new HttpResponseMessage(_status)
                {
                    Content = new StringContent(
                        """{"error":{"code":"unauthorized","message":"Not authenticated."}}""",
                        Encoding.UTF8,
                        "application/json")
                });
            }

            Assert.Equal("/api/v1/auth/me", request.RequestUri?.AbsolutePath);
            Assert.Equal(Sid, request.Headers.GetValues("X-Session-Id").Single());
            Assert.Equal("oak", request.Headers.GetValues("X-Tenant-Slug").Single());

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"userId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","email":"admin@oak.schools.local","displayName":"Ada Admin","roles":["headteacher"],"preferredLanguage":"en","preferredTheme":"dark"}""",
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }
}
