using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class TenantSlugTests
{
    [Theory]
    [InlineData("ab")]
    [InlineData("greenfield-primary")]
    [InlineData("school_01")]
    [InlineData("A1")]
    [InlineData("riverside-academy-2024")]
    public void Create_accepts_valid_slugs(string value)
    {
        var slug = TenantSlug.Create(value);

        Assert.Equal(value.Trim().ToLowerInvariant(), slug.Value);
    }

    [Fact]
    public void Create_normalises_to_lowercase_and_trims()
    {
        var slug = TenantSlug.Create("  GreenField-Primary  ");

        Assert.Equal("greenfield-primary", slug.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_null_or_whitespace(string? value)
    {
        var ex = Assert.Throws<ArgumentException>(() => TenantSlug.Create(value!));
        Assert.Equal("value", ex.ParamName);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public void Create_rejects_invalid_length(string value)
    {
        var ex = Assert.Throws<ArgumentException>(() => TenantSlug.Create(value));
        Assert.Contains("between 2 and 63", ex.Message);
    }

    [Theory]
    [InlineData("bad slug")]
    [InlineData("school@home")]
    [InlineData("café")]
    [InlineData("school.primary")]
    [InlineData("school/primary")]
    public void Create_rejects_invalid_characters(string value)
    {
        var ex = Assert.Throws<ArgumentException>(() => TenantSlug.Create(value));
        Assert.Contains("letters, digits, hyphens, and underscores", ex.Message);
    }

    [Theory]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("-both-")]
    public void Create_rejects_leading_or_trailing_hyphen(string value)
    {
        var ex = Assert.Throws<ArgumentException>(() => TenantSlug.Create(value));
        Assert.Contains("start or end with a hyphen", ex.Message);
    }

    [Fact]
    public void ToDatabaseName_prefixes_school_and_replaces_hyphens()
    {
        var slug = TenantSlug.Create("greenfield-primary");

        Assert.Equal("school_greenfield_primary", slug.ToDatabaseName());
    }

    [Fact]
    public void ToDatabaseName_keeps_underscores()
    {
        var slug = TenantSlug.Create("school_01");

        Assert.Equal("school_school_01", slug.ToDatabaseName());
    }

    [Fact]
    public void ToString_returns_value()
    {
        var slug = TenantSlug.Create("demo-school");

        Assert.Equal("demo-school", slug.ToString());
    }
}
