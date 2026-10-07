using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

/// <summary>SEC-03: website SSO start URL.</summary>
public sealed class OidcStartUrlTests
{
    [Fact]
    public void Build_includes_idp_tenant_and_return_path()
    {
        var idpId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var url = OidcStartUrl.Build("http://localhost:8080/", idpId, "oak", "/app/pupils");

        Assert.Equal(
            "http://localhost:8080/api/v1/auth/oidc/start?idpId=aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee&tenant=oak&returnPath=%2Fapp%2Fpupils",
            url);
    }

    [Fact]
    public void ResolveBrowserApiBase_prefers_public_base_over_in_network_base()
    {
        var resolved = OidcStartUrl.ResolveBrowserApiBase("http://localhost:8080/", "http://api:8080");

        Assert.Equal("http://localhost:8080", resolved);
    }

    [Fact]
    public void ResolveBrowserApiBase_falls_back_to_server_base_url()
    {
        var resolved = OidcStartUrl.ResolveBrowserApiBase(null, "http://localhost:8080/");

        Assert.Equal("http://localhost:8080", resolved);
    }
}
