using Microsoft.AspNetCore.Http;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class ThemeServiceTests
{
    [Fact]
    public void Constructor_seeds_session_from_cookie()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = $"{ThemeService.CookieName}=dark";
        var session = new SessionState();

        var themes = new ThemeService(session, new HttpContextAccessor { HttpContext = http });

        Assert.Equal(UiThemes.Dark, themes.Current);
        Assert.Equal(UiThemes.Dark, session.Theme);
        Assert.True(themes.CookieMatches(UiThemes.Dark));
    }

    [Fact]
    public void SetTheme_normalises_and_notifies()
    {
        var session = new SessionState();
        var changed = 0;
        session.Changed += () => changed++;
        var themes = new ThemeService(session, new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

        themes.SetTheme("DARK");

        Assert.Equal(UiThemes.Dark, session.Theme);
        Assert.Equal(1, changed);
        Assert.Contains(UiThemes.Light, themes.Supported);
        Assert.Contains(UiThemes.Dark, themes.Supported);
    }

    [Fact]
    public void Unsupported_theme_falls_back_to_light()
    {
        var session = new SessionState();
        var themes = new ThemeService(session, new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

        themes.SetTheme("sepia");

        Assert.Equal(UiThemes.Light, session.Theme);
    }

    [Fact]
    public void SwitchPath_uses_supported_theme_and_local_redirect()
    {
        var path = ThemeService.SwitchPath("DARK", "/mis/settings");

        Assert.Equal("/theme?theme=dark&redirectUri=%2Fmis%2Fsettings", path);
    }

    [Fact]
    public void CookieMatches_is_false_when_cookie_missing()
    {
        var themes = new ThemeService(
            new SessionState(),
            new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

        Assert.False(themes.CookieMatches(UiThemes.Light));
    }
}
