using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class SchoolYearTests
{
    [Fact]
    public void Create_sets_identity_country_name_sequence_and_created_at()
    {
        var countryId = Guid.CreateVersion7();
        var before = DateTimeOffset.UtcNow;

        var year = SchoolYear.Create(countryId, "  Year 1  ", 3);

        Assert.NotEqual(Guid.Empty, year.Id);
        Assert.NotEqual(countryId, year.Id);
        Assert.Equal(countryId, year.CountryId);
        Assert.Equal("Year 1", year.Name);
        Assert.Equal(3, year.Sequence);
        Assert.True(year.CreatedAt >= before);
        Assert.Null(year.DeletedAt);
        Assert.False(year.IsDeleted);
    }

    [Fact]
    public void Create_rejects_empty_country_id()
    {
        var ex = Assert.Throws<ArgumentException>(() => SchoolYear.Create(Guid.Empty, "Nursery", 1));

        Assert.Equal("countryId", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_blank_or_overlong_name()
    {
        Assert.Equal(
            "name",
            Assert.Throws<ArgumentException>(() =>
                SchoolYear.Create(Guid.CreateVersion7(), " ", 1)).ParamName);
        Assert.Equal(
            "name",
            Assert.Throws<ArgumentException>(() =>
                SchoolYear.Create(Guid.CreateVersion7(), new string('A', 31), 1)).ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_rejects_non_positive_sequence(int sequence)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SchoolYear.Create(Guid.CreateVersion7(), "Nursery", sequence));
    }

    [Fact]
    public void Update_changes_country_name_and_sequence()
    {
        var countryId = Guid.CreateVersion7();
        var otherCountryId = Guid.CreateVersion7();
        var year = SchoolYear.Create(countryId, "Nursery", 1);

        year.Update(otherCountryId, " Reception ", 2);

        Assert.Equal(otherCountryId, year.CountryId);
        Assert.Equal("Reception", year.Name);
        Assert.Equal(2, year.Sequence);
    }

    [Fact]
    public void SoftDelete_sets_deleted_at_and_prevents_updates()
    {
        var year = SchoolYear.Create(Guid.CreateVersion7(), "Nursery", 1);

        year.SoftDelete();

        Assert.True(year.IsDeleted);
        Assert.NotNull(year.DeletedAt);
        Assert.Throws<InvalidOperationException>(() =>
            year.Update(Guid.CreateVersion7(), "Reception", 2));
    }
}
