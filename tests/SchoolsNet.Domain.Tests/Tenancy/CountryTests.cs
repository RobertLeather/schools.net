using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class CountryTests
{
    [Fact]
    public void Create_sets_id_name_and_created_at()
    {
        var before = DateTimeOffset.UtcNow;

        var country = Country.Create("  Wales  ", " GB ");

        Assert.NotEqual(Guid.Empty, country.Id);
        Assert.Equal("Wales", country.Name);
        Assert.Equal("GB", country.CountryCode);
        Assert.True(country.CreatedAt >= before);
        Assert.Null(country.DeletedAt);
        Assert.False(country.IsDeleted);
    }

    [Fact]
    public void Create_rejects_blank_name()
    {
        var ex = Assert.Throws<ArgumentException>(() => Country.Create("  ", "GB"));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_name_longer_than_max()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Country.Create(new string('A', Country.NameMaxLength + 1), "GB"));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Rename_updates_trimmed_name()
    {
        var country = Country.Create("Wales", "GB");

        country.Rename("  England  ");

        Assert.Equal("England", country.Name);
        Assert.Equal("GB", country.CountryCode);
        Assert.False(country.IsDeleted);
    }

    [Fact]
    public void Rename_rejects_blank_name()
    {
        var country = Country.Create("Wales", "GB");

        var ex = Assert.Throws<ArgumentException>(() => country.Rename(" "));

        Assert.Equal("name", ex.ParamName);
        Assert.Equal("Wales", country.Name);
    }

    [Fact]
    public void SoftDelete_sets_deleted_at()
    {
        var country = Country.Create("Wales", "GB");

        country.SoftDelete();

        Assert.True(country.IsDeleted);
        Assert.NotNull(country.DeletedAt);
    }

    [Fact]
    public void SoftDelete_is_idempotent()
    {
        var country = Country.Create("Wales", "GB");
        country.SoftDelete();
        var firstDeletedAt = country.DeletedAt;

        country.SoftDelete();

        Assert.Equal(firstDeletedAt, country.DeletedAt);
    }

    [Fact]
    public void Rename_after_delete_throws()
    {
        var country = Country.Create("Wales", "GB");
        country.SoftDelete();

        Assert.Throws<InvalidOperationException>(() => country.Rename("England"));
    }

    [Fact]
    public void Create_rejects_blank_country_code()
    {
        var ex = Assert.Throws<ArgumentException>(() => Country.Create("Wales", " "));

        Assert.Equal("countryCode", ex.ParamName);
    }

    [Fact]
    public void Update_changes_name_and_country_code()
    {
        var country = Country.Create("Wales", "GB");

        country.Update("Cymru", " CY ");

        Assert.Equal("Cymru", country.Name);
        Assert.Equal("CY", country.CountryCode);
    }

    [Fact]
    public void Update_rejects_blank_country_code_without_changing_country()
    {
        var country = Country.Create("Wales", "GB");

        var ex = Assert.Throws<ArgumentException>(() => country.Update("Cymru", " "));

        Assert.Equal("countryCode", ex.ParamName);
        Assert.Equal("Wales", country.Name);
        Assert.Equal("GB", country.CountryCode);
    }
}
