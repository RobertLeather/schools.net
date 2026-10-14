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
    public void SwitchPath_includes_tenant_for_country_validation()
    {
        var path = LanguageService.SwitchPath("cy", "/mis/settings", "oak");

        Assert.Equal("/culture?culture=cy&redirectUri=%2Fmis%2Fsettings&tenant=oak", path);
    }

    [Fact]
    public void HasPersistedCookie_is_true_when_culture_cookie_present()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = $"{CookieRequestCultureProvider.DefaultCookieName}=c=cy|uic=cy";
        var languages = CreateService(new SessionState(), http);

        Assert.True(languages.HasPersistedCookie);
    }

    [Fact]
    public void Country_languages_limit_available_cultures_and_reject_other_selections()
    {
        var session = new SessionState();
        session.Language = "en";
        var languages = CreateService(session);

        var changed = languages.SetCountryLanguages(
            [new CountryLanguageOption("Español", "es")],
            defaultCulture: "es");

        Assert.True(changed);
        Assert.Equal("es", languages.Current);
        Assert.Equal(["es"], languages.Supported);
        Assert.Equal("Español", Assert.Single(languages.Options).Name);

        languages.SetLanguage("en");

        Assert.Equal("es", languages.Current);
    }

    [Fact]
    public void Country_change_to_single_english_language_updates_current_culture()
    {
        var session = new SessionState();
        session.Language = "cy";
        var languages = CreateService(session);

        var changed = languages.SetCountryLanguages(
            [new CountryLanguageOption("English", "en")],
            defaultCulture: "en");

        Assert.True(changed);
        Assert.Equal("en", languages.Current);
        Assert.Equal("en", CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
    }

    [Fact]
    public void Empty_country_language_list_disables_language_selection()
    {
        var session = new SessionState();
        session.Language = "cy";
        var languages = CreateService(session);

        var changed = languages.SetCountryLanguages([], defaultCulture: null);

        Assert.True(changed);
        Assert.Equal("en", languages.Current);
        Assert.Empty(languages.Supported);
        Assert.False(languages.HasOptions);
    }
}
