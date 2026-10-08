using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class TenantTests
{
    [Fact]
    public void Provision_sets_database_name_from_slug_and_raises_event()
    {
        var slug = TenantSlug.Create("greenfield-primary");

        var tenant = Tenant.Provision(slug, "Greenfield Primary", SchoolPhase.Primary);

        Assert.Equal("school_greenfield_primary", tenant.DatabaseName);
        Assert.Equal(TenantStatus.Provisional, tenant.Status);
        Assert.Equal("Greenfield Primary", tenant.Name);
        Assert.Equal(slug, tenant.Slug);
        Assert.Equal("en", tenant.DefaultLanguage);
        Assert.False(tenant.IsDeleted);

        var provisioned = Assert.Single(tenant.DomainEvents.OfType<TenantProvisioned>());
        Assert.Equal(tenant.Id, provisioned.TenantId);
        Assert.Equal(slug.Value, provisioned.Slug);
        Assert.Equal(tenant.DatabaseName, provisioned.DatabaseName);
    }

    [Fact]
    public void Provision_uses_explicit_database_name_when_provided()
    {
        var slug = TenantSlug.Create("demo");
        var tenant = Tenant.Provision(
            slug,
            "Demo School",
            SchoolPhase.Secondary,
            databaseName: "school_custom_db");

        Assert.Equal("school_custom_db", tenant.DatabaseName);
    }

    [Fact]
    public void Provision_normalises_default_language()
    {
        var tenant = Tenant.Provision(
            TenantSlug.Create("welsh-school"),
            "Ysgol",
            SchoolPhase.Primary,
            defaultLanguage: "CY");

        Assert.Equal("cy", tenant.DefaultLanguage);
    }

    [Fact]
    public void Provision_rejects_blank_name()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Tenant.Provision(TenantSlug.Create("ok"), "  ", SchoolPhase.Primary));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void AssignToMat_sets_mat_id()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("oak"), "Oak Primary", SchoolPhase.Primary);
        var matId = Guid.CreateVersion7();

        tenant.AssignToMat(matId);

        Assert.Equal(matId, tenant.MatId);
    }

    [Fact]
    public void Activate_sets_active_from_provisional()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("active-me"), "School", SchoolPhase.Primary);

        tenant.Activate();

        Assert.Equal(TenantStatus.Active, tenant.Status);
    }

    [Fact]
    public void Suspend_sets_suspended()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("suspend-me"), "School", SchoolPhase.Primary);
        tenant.Activate();

        tenant.Suspend();

        Assert.Equal(TenantStatus.Suspended, tenant.Status);
    }

    [Fact]
    public void SoftDelete_marks_deleted_and_sets_DeletedAt()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("delete-me"), "School", SchoolPhase.Primary);
        tenant.Activate();

        tenant.SoftDelete();

        Assert.Equal(TenantStatus.Deleted, tenant.Status);
        Assert.True(tenant.IsDeleted);
        Assert.NotNull(tenant.DeletedAt);
    }

    [Fact]
    public void Activate_rejects_deleted_tenant()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("gone"), "School", SchoolPhase.Primary);
        tenant.SoftDelete();

        var ex = Assert.Throws<InvalidOperationException>(() => tenant.Activate());
        Assert.Contains("deleted", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Suspend_rejects_deleted_tenant()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("gone2"), "School", SchoolPhase.Primary);
        tenant.SoftDelete();

        var ex = Assert.Throws<InvalidOperationException>(() => tenant.Suspend());
        Assert.Contains("deleted", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Activate_after_suspend_restores_active()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("resume"), "School", SchoolPhase.AllThrough);
        tenant.Activate();
        tenant.Suspend();

        tenant.Activate();

        Assert.Equal(TenantStatus.Active, tenant.Status);
    }
}
