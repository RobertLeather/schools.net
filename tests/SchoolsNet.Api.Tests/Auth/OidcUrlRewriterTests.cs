using Microsoft.AspNetCore.Http;
using SchoolsNet.Api.Http;
using SchoolsNet.Application.Common;
using SchoolsNet.Infrastructure.Oidc;

namespace SchoolsNet.Api.Tests.Auth;

/// <summary>SEC-03: browser vs back-channel OIDC authority mapping.</summary>
public sealed class OidcUrlRewriterTests
{
    [Fact]
    public void Rewrites_public_issuer_urls_onto_the_container_backchannel()
    {
        var rewritten = OidcUrlRewriter.RewriteToBackchannel(
            "http://localhost:8082/token",
            "http://localhost:8082",
            "http://idp:8082");

        Assert.Equal("http://idp:8082/token", rewritten);
    }

    [Fact]
    public void Leaves_url_unchanged_when_backchannel_is_absent()
    {
        var url = "http://localhost:8082/jwks";
        Assert.Equal(url, OidcUrlRewriter.RewriteToBackchannel(url, "http://localhost:8082", null));
    }

    [Fact]
    public void Discovery_url_uses_well_known_openid_configuration()
    {
        Assert.Equal(
            "http://localhost:8082/.well-known/openid-configuration",
            OidcUrlRewriter.DiscoveryUrl("http://localhost:8082/"));
    }

    [Fact]
    public void Oidc_error_codes_map_to_401()
    {
        Assert.Equal(StatusCodes.Status401Unauthorized, ApiResults.MapStatus(AppErrorCodes.OidcFailed));
        Assert.Equal(StatusCodes.Status401Unauthorized, ApiResults.MapStatus(AppErrorCodes.OidcInvalidState));
    }
}
