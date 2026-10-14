using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class LanguageTests
{
    [Fact]
    public void Create_sets_id_country_name_and_created_at()
    {
        var countryId = Guid.CreateVersion7();
        var before = DateTimeOffset.UtcNow;

        var language = Language.Create(countryId, "  Cymraeg  ", "cy");

        Assert.NotEqual(Guid.Empty, language.Id);
        Assert.NotEqual(countryId, language.Id);
        Assert.Equal(countryId, language.CountryId);
        Assert.Equal("Cymraeg", language.Name);
        Assert.Equal("cy", language.CultureCode);
        Assert.True(language.CreatedAt >= before);
        Assert.Null(language.DeletedAt);
        Assert.False(language.IsDeleted);
    }

    [Fact]
    public void Create_rejects_empty_country_id()
    {
        var ex = Assert.Throws<ArgumentException>(() => Language.Create(Guid.Empty, "Saesneg", "en"));

        Assert.Equal("countryId", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_blank_name()
    {
        var ex = Assert.Throws<ArgumentException>(() => Language.Create(Guid.CreateVersion7(), " ", "cy"));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_name_longer_than_max()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Language.Create(Guid.CreateVersion7(), new string('A', Language.NameMaxLength + 1), "cy"));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Rename_updates_trimmed_name()
    {
        var language = Language.Create(Guid.CreateVersion7(), "Saesneg", "en");

        language.Rename("  English  ");

        Assert.Equal("English", language.Name);
    }

    [Fact]
    public void SoftDelete_sets_deleted_at_and_is_idempotent()
    {
        var language = Language.Create(Guid.CreateVersion7(), "Cymraeg", "cy");

        language.SoftDelete();
        var deletedAt = language.DeletedAt;
        language.SoftDelete();

        Assert.True(language.IsDeleted);
        Assert.NotNull(deletedAt);
        Assert.Equal(deletedAt, language.DeletedAt);
    }

    [Fact]
    public void Rename_after_delete_throws()
    {
        var language = Language.Create(Guid.CreateVersion7(), "Cymraeg", "cy");
        language.SoftDelete();

        Assert.Throws<InvalidOperationException>(() => language.Rename("Welsh"));
    }
}
