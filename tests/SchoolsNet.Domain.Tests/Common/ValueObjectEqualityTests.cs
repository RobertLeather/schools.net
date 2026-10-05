using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Common;

public sealed class ValueObjectEqualityTests
{
    [Fact]
    public void TenantSlug_equal_when_values_match()
    {
        var a = TenantSlug.Create("Greenfield-Primary");
        var b = TenantSlug.Create("greenfield-primary");

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void TenantSlug_not_equal_when_values_differ()
    {
        var a = TenantSlug.Create("school-a");
        var b = TenantSlug.Create("school-b");

        Assert.NotEqual(a, b);
        Assert.True(a != b);
        Assert.False(a == b);
    }

    [Fact]
    public void PersonName_equal_when_components_match()
    {
        var a = PersonName.Create("Ada", "Lovelace", "Addie");
        var b = PersonName.Create("Ada", "Lovelace", "Addie");

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void PersonName_not_equal_when_preferred_differs()
    {
        var a = PersonName.Create("Ada", "Lovelace");
        var b = PersonName.Create("Ada", "Lovelace", "Addie");

        Assert.NotEqual(a, b);
        Assert.True(a != b);
    }

    [Fact]
    public void PersonName_not_equal_when_family_differs()
    {
        var a = PersonName.Create("Ada", "Lovelace");
        var b = PersonName.Create("Ada", "Byron");

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Different_value_object_types_are_not_equal()
    {
        var slug = TenantSlug.Create("ada-lovelace");
        object name = PersonName.Create("Ada", "Lovelace");

        Assert.False(slug.Equals(name));
    }
}
