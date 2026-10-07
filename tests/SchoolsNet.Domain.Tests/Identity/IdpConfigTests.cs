using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Domain.Tests.Identity;

public sealed class IdpConfigTests
{
    [Fact]
    public void Create_oidc_requires_authority_and_client_id()
    {
        var config = IdpConfig.Create(
            IdpProviderType.Oidc,
            "Sandbox IdP",
            authority: "http://localhost:8082/",
            clientId: "schoolsnet-dev",
            backchannelAuthority: "http://idp:8082/");

        Assert.Equal("Sandbox IdP", config.Name);
        Assert.Equal("http://localhost:8082", config.Authority);
        Assert.Equal("schoolsnet-dev", config.ClientId);
        Assert.Equal("http://idp:8082", config.BackchannelAuthority);
        Assert.True(config.IsEnabled);
    }

    [Fact]
    public void Create_oidc_rejects_missing_authority()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            IdpConfig.Create(IdpProviderType.Oidc, "Sandbox", clientId: "client"));

        Assert.Equal("authority", ex.ParamName);
    }

    [Fact]
    public void Create_oidc_rejects_missing_client_id()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            IdpConfig.Create(IdpProviderType.Oidc, "Sandbox", authority: "http://localhost:8082"));

        Assert.Equal("clientId", ex.ParamName);
    }

    [Fact]
    public void SetBackchannelAuthority_trims_trailing_slash()
    {
        var config = IdpConfig.Create(
            IdpProviderType.Oidc,
            "Sandbox IdP",
            authority: "http://localhost:8082",
            clientId: "schoolsnet-dev");

        config.SetBackchannelAuthority("http://idp:8082/");

        Assert.Equal("http://idp:8082", config.BackchannelAuthority);
    }

    [Fact]
    public void Create_saml_requires_metadata()
    {
        Assert.Throws<ArgumentException>(() =>
            IdpConfig.Create(IdpProviderType.Saml, "AD FS"));

        var config = IdpConfig.Create(
            IdpProviderType.Saml,
            "AD FS",
            metadataUrl: "https://idp.example/metadata");

        Assert.Equal(IdpProviderType.Saml, config.ProviderType);
        Assert.Equal("https://idp.example/metadata", config.MetadataUrl);
    }
}
