using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.Tenancy;

public class SupportedLanguagePreferenceTests
{
    [Theory]
    [InlineData("en", "en")]
    [InlineData("CY", "cy")]
    [InlineData("es-ES", "es")]
    [InlineData("bg", "bg")]
    [InlineData("fr", "en")]
    public void Normalise_maps_to_launch_or_english(string input, string expected)
    {
        Assert.Equal(expected, SupportedLanguages.Normalise(input));
    }
}
