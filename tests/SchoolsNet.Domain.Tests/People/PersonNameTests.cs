using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Tests.People;

public sealed class PersonNameTests
{
    [Fact]
    public void Create_trims_and_stores_names()
    {
        var name = PersonName.Create("  Ada  ", "  Lovelace  ", "  Addie  ");

        Assert.Equal("Ada", name.GivenName);
        Assert.Equal("Lovelace", name.FamilyName);
        Assert.Equal("Addie", name.PreferredName);
    }

    [Fact]
    public void Create_treats_blank_preferred_as_null()
    {
        var name = PersonName.Create("Ada", "Lovelace", "   ");

        Assert.Null(name.PreferredName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_requires_given_name(string? given)
    {
        var ex = Assert.Throws<ArgumentException>(() => PersonName.Create(given!, "Lovelace"));
        Assert.Equal("givenName", ex.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_requires_family_name(string? family)
    {
        var ex = Assert.Throws<ArgumentException>(() => PersonName.Create("Ada", family!));
        Assert.Equal("familyName", ex.ParamName);
    }

    [Fact]
    public void DisplayName_without_preferred_is_given_and_family()
    {
        var name = PersonName.Create("Ada", "Lovelace");

        Assert.Equal("Ada Lovelace", name.DisplayName);
        Assert.Equal("Ada Lovelace", name.ToString());
    }

    [Fact]
    public void DisplayName_with_preferred_uses_preferred_only()
    {
        var name = PersonName.Create("Ada", "Lovelace", "Addie");

        Assert.Equal("Addie", name.DisplayName);
        Assert.Equal("Addie", name.ToString());
    }
}
