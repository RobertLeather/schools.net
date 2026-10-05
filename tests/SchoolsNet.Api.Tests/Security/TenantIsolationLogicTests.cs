using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Middleware;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Context;
using SchoolsNet.Infrastructure.Options;
using SchoolsNet.Infrastructure.Persistence;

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

    [Fact]
    public async Task Middleware_binds_catalog_database_name_and_ignores_client_database_header()
    {
        var oak = Tenant.Provision(TenantSlug.Create("oak"), "Oak Primary", SchoolPhase.Primary);
        var tenants = new Mock<ITenantRepository>();
        tenants
            .Setup(t => t.GetBySlugAsync(It.IsAny<TenantSlug>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(oak);

        var http = new DefaultHttpContext();
        http.Request.Method = "GET";
        http.Request.Path = "/api/v1/pupils";
        http.Request.Headers[ApiResults.TenantSlugHeaderName] = "oak";
        http.Request.Headers["X-Database-Name"] = "school_river";

        var tenantContext = new TenantContext();
        var middleware = new TenantResolutionMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(http, tenantContext, tenants.Object);

        Assert.True(tenantContext.IsResolved);
        Assert.Equal("oak", tenantContext.Slug);
        Assert.Equal("school_oak", tenantContext.DatabaseName);
        Assert.NotEqual("school_river", tenantContext.DatabaseName);
    }

    [Fact]
    public void School_db_factory_opens_distinct_catalog_databases_and_rejects_injection()
    {
        var factory = new SchoolDbContextFactory(Options.Create(new SchoolsNetOptions
        {
            PlatformConnectionString = "Host=localhost;Database=schoolsnet_platform;Username=schoolsnet;Password=dev"
        }));

        using var oak = factory.Create("school_oak");
        using var river = factory.Create("school_river");

        Assert.Equal("school_oak", oak.Database.GetDbConnection().Database);
        Assert.Equal("school_river", river.Database.GetDbConnection().Database);
        Assert.NotEqual(oak.Database.GetDbConnection().Database, river.Database.GetDbConnection().Database);

        Assert.Throws<ArgumentException>(() => factory.Create("school_oak; DROP DATABASE school_river"));
        Assert.Throws<ArgumentException>(() => factory.Create("school oak"));
    }

    [Fact]
    public void School_db_accessor_does_not_open_a_database_when_tenant_is_unresolved()
    {
        var factory = new Mock<ISchoolDbContextFactory>(MockBehavior.Strict);
        var accessor = new SchoolDbContextAccessor(new TenantContext(), factory.Object);

        var ex = Assert.Throws<InvalidOperationException>(() => _ = accessor.DbContext);

        Assert.Contains("not resolved", ex.Message, StringComparison.OrdinalIgnoreCase);
        factory.Verify(f => f.Create(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void School_db_accessor_opens_only_the_resolved_catalog_database()
    {
        var factory = new Mock<ISchoolDbContextFactory>(MockBehavior.Strict);
        factory
            .Setup(f => f.Create("school_oak"))
            .Throws(new InvalidOperationException("opened:school_oak"));

        var tenant = new TenantContext
        {
            TenantId = Guid.CreateVersion7(),
            Slug = "oak",
            DatabaseName = "school_oak"
        };
        var accessor = new SchoolDbContextAccessor(tenant, factory.Object);

        var ex = Assert.Throws<InvalidOperationException>(() => _ = accessor.DbContext);
        Assert.Equal("opened:school_oak", ex.Message);
        factory.Verify(f => f.Create("school_oak"), Times.Once);
        factory.Verify(f => f.Create("school_river"), Times.Never);
    }
}
