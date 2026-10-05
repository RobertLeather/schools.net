using Microsoft.AspNetCore.Http;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public class LanguageServiceTests
{
    private static LanguageService CreateService(SessionState session)
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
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
}
