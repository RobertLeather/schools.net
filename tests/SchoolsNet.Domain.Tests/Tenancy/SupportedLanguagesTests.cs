using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Tests.Tenancy;

public sealed class SupportedLanguagesTests
{
    [Fact]
    public void Launch_contains_en_cy_es_bg()
    {
        Assert.Equal(["en", "cy", "es", "bg"], SupportedLanguages.Launch);
    }

    [Theory]
    [InlineData(null, "en")]
    [InlineData("", "en")]
    [InlineData("   ", "en")]
    [InlineData("en", "en")]
    [InlineData("EN", "en")]
    [InlineData("cy", "cy")]
    [InlineData("es-ES", "es")]
    [InlineData("bg-BG", "bg")]
    [InlineData("xx", "en")]
    [InlineData("zz", "en")]
    public void Normalise_maps_to_supported_or_en(string? input, string expected)
    {
        Assert.Equal(expected, SupportedLanguages.Normalise(input));
    }

    [Fact]
    public void IsSupported_is_case_insensitive_for_launch_languages()
    {
        Assert.True(SupportedLanguages.IsSupported("EN"));
        Assert.True(SupportedLanguages.IsSupported("Cy"));
        Assert.False(SupportedLanguages.IsSupported(""));
        Assert.False(SupportedLanguages.IsSupported("zz"));
    }

    [Fact]
    public void Register_adds_two_letter_culture()
    {
        const string culture = "pt";

        SupportedLanguages.Register(culture);

        Assert.True(SupportedLanguages.IsSupported(culture));
        Assert.Equal(culture, SupportedLanguages.Normalise("pt-BR"));
        Assert.Contains(culture, SupportedLanguages.All);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_rejects_blank(string? culture)
    {
        Assert.Throws<ArgumentException>(() => SupportedLanguages.Register(culture!));
    }

    [Theory]
    [InlineData("e")]
    [InlineData("eng")]
    [InlineData("engl")]
    public void Register_rejects_non_two_letter_codes(string culture)
    {
        var ex = Assert.Throws<ArgumentException>(() => SupportedLanguages.Register(culture));
        Assert.Contains("two-letter", ex.Message);
    }
}
