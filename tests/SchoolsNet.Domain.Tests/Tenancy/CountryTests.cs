using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class CountryTests
{
    [Fact]
    public void Create_sets_id_name_and_created_at()
    {
        var before = DateTimeOffset.UtcNow;

        var country = Country.Create("  Wales  ");

        Assert.NotEqual(Guid.Empty, country.Id);
        Assert.Equal("Wales", country.Name);
        Assert.True(country.CreatedAt >= before);
        Assert.Null(country.DeletedAt);
        Assert.False(country.IsDeleted);
    }

    [Fact]
    public void Create_rejects_blank_name()
    {
        var ex = Assert.Throws<ArgumentException>(() => Country.Create("  "));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_name_longer_than_max()
    {
        var ex = Assert.Throws<ArgumentException>(() => Country.Create(new string('A', Country.NameMaxLength + 1)));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Rename_updates_trimmed_name()
    {
        var country = Country.Create("Wales");

        country.Rename("  England  ");

        Assert.Equal("England", country.Name);
        Assert.False(country.IsDeleted);
    }

    [Fact]
    public void Rename_rejects_blank_name()
    {
        var country = Country.Create("Wales");

        var ex = Assert.Throws<ArgumentException>(() => country.Rename(" "));

        Assert.Equal("name", ex.ParamName);
        Assert.Equal("Wales", country.Name);
    }

    [Fact]
    public void SoftDelete_sets_deleted_at()
    {
        var country = Country.Create("Wales");

        country.SoftDelete();

        Assert.True(country.IsDeleted);
        Assert.NotNull(country.DeletedAt);
    }

    [Fact]
    public void SoftDelete_is_idempotent()
    {
        var country = Country.Create("Wales");
        country.SoftDelete();
        var firstDeletedAt = country.DeletedAt;

        country.SoftDelete();

        Assert.Equal(firstDeletedAt, country.DeletedAt);
    }

    [Fact]
    public void Rename_after_delete_throws()
    {
        var country = Country.Create("Wales");
        country.SoftDelete();

        Assert.Throws<InvalidOperationException>(() => country.Rename("England"));
    }
}
