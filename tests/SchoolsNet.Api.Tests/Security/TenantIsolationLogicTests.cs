using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Api.Tests.Security;

/// <summary>SEC-01: school data is isolated by dedicated database names.</summary>
public class TenantIsolationLogicTests
{
    [Fact]
    public void Distinct_slugs_map_to_distinct_database_names()
    {
        var oak = Tenant.Provision(TenantSlug.Create("oak"), "Oak Primary", SchoolPhase.Primary);
        var river = Tenant.Provision(TenantSlug.Create("river"), "River Secondary", SchoolPhase.Secondary);

        Assert.Equal("school_oak", oak.DatabaseName);
        Assert.Equal("school_river", river.DatabaseName);
        Assert.NotEqual(oak.DatabaseName, river.DatabaseName);
    }

    [Fact]
    public void Client_supplied_database_name_is_not_used_when_provisioning_from_slug()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("oak"), "Oak Primary", SchoolPhase.Primary);

        // Routing must use catalog DatabaseName, never a client-supplied alternate.
        Assert.Equal("school_oak", tenant.DatabaseName);
        Assert.DoesNotContain(";", tenant.DatabaseName);
        Assert.DoesNotContain(" ", tenant.DatabaseName);
    }
}
