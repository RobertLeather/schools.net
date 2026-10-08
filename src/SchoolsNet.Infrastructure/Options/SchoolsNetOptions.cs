namespace SchoolsNet.Infrastructure.Options;

public sealed class SchoolsNetOptions
{
    public const string SectionName = "SchoolsNet";

    public string PlatformConnectionString { get; set; } = string.Empty;

    public string RedisConnectionString { get; set; } = string.Empty;

    public bool SeedDemoTenants { get; set; }

    public int SessionLifetimeHours { get; set; } = 8;

    /// <summary>Public URL of the API used as the OIDC redirect_uri (browser-facing).</summary>
    public string PublicApiBaseUrl { get; set; } = "http://localhost:8080";

    /// <summary>Public URL of the website used after OIDC callback.</summary>
    public string WebsiteBaseUrl { get; set; } = "http://localhost:8081";

    public SandboxOidcOptions SandboxOidc { get; set; } = new();

    /// <summary>XFR-03: School to School endpoint and credentials (from secrets / env).</summary>
    public S2SOptions S2S { get; set; } = new();
}

public sealed class S2SOptions
{
    public string? Endpoint { get; set; }

    public string? Username { get; set; }

    public string? Password { get; set; }
}

public sealed class SandboxOidcOptions
{
    public string? Authority { get; set; }

    public string? BackchannelAuthority { get; set; }

    public string ClientId { get; set; } = "schoolsnet-dev";

    public string Name { get; set; } = "Sandbox IdP";
}
