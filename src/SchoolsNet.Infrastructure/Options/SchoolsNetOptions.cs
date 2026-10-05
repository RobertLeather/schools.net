namespace SchoolsNet.Infrastructure.Options;

public sealed class SchoolsNetOptions
{
    public const string SectionName = "SchoolsNet";

    public string PlatformConnectionString { get; set; } = string.Empty;

    public string RedisConnectionString { get; set; } = string.Empty;

    public bool SeedDemoTenants { get; set; }

    public int SessionLifetimeHours { get; set; } = 8;
}
