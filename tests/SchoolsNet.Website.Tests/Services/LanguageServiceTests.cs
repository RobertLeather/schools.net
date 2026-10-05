using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public class LanguageServiceTests
{
    private static LanguageService CreateService(SessionState session, HttpContext? http = null)
    {
        var accessor = new HttpContextAccessor { HttpContext = http ?? new DefaultHttpContext() };
        return new LanguageService(session, accessor);
    }

    [Fact]
    public void SetLanguage_normalises_and_notifies()
    {
        var session = new SessionState();
        var changed = 0;
        session.Changed += () => changed++;
        var languages = CreateService(session);

        languages.SetLanguage("ES");

        Assert.Equal("es", session.Language);
        Assert.Equal(1, changed);
        Assert.Contains("es", languages.Supported);
        Assert.Contains("cy", languages.Supported);
        Assert.Contains("bg", languages.Supported);
        Assert.Contains("en", languages.Supported);
    }

    [Fact]
    public void Unsupported_language_falls_back_to_english()
    {
        var session = new SessionState();
        var languages = CreateService(session);

        languages.SetLanguage("fr");

        Assert.Equal("en", session.Language);
    }

    [Fact]
    public void Constructor_seeds_session_from_request_culture()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            var http = new DefaultHttpContext();
            http.Features.Set<IRequestCultureFeature>(
                new RequestCultureFeature(new RequestCulture("cy"), provider: null));
            var session = new SessionState();

            var languages = CreateService(session, http);

            Assert.Equal("cy", languages.Current);
            Assert.Equal("cy", session.Language);
            Assert.Equal("cy", CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public void SwitchPath_uses_supported_culture_and_local_redirect()
    {
        var path = LanguageService.SwitchPath("ES", "/login?tenant=oak");

        Assert.Equal("/culture?culture=es&redirectUri=%2Flogin%3Ftenant%3Doak", path);
    }

    [Fact]
    public void HasPersistedCookie_is_true_when_culture_cookie_present()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = $"{CookieRequestCultureProvider.DefaultCookieName}=c=cy|uic=cy";
        var languages = CreateService(new SessionState(), http);

        Assert.True(languages.HasPersistedCookie);
    }
}
