using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public class SessionStateTests
{
    [Fact]
    public void Clear_removes_auth_but_keeps_tenant_and_language()
    {
        var session = new SessionState
        {
            SessionId = "abc",
            TenantSlug = "oak",
            Language = "cy",
            Theme = "dark",
            Email = "a@b.c",
            DisplayName = "Ada",
            Roles = ["teacher"]
        };

        session.Clear();

        Assert.False(session.IsAuthenticated);
        Assert.Null(session.SessionId);
        Assert.Equal("oak", session.TenantSlug);
        Assert.Equal("cy", session.Language);
        Assert.Equal("light", session.Theme);
    }

    [Fact]
    public void ApplyLogin_sets_auth_and_tenant()
    {
        var session = new SessionState();
        session.ApplyLogin("sid", "oak", "a@b.c", "Ada", ["teacher"], "dark");

        Assert.True(session.IsAuthenticated);
        Assert.Equal("sid", session.SessionId);
        Assert.Equal("oak", session.TenantSlug);
        Assert.Equal("Ada", session.DisplayName);
        Assert.Equal(["teacher"], session.Roles);
        Assert.Equal("dark", session.Theme);
    }
}
