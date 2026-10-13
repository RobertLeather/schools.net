using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase7UiStringTests
{
    [Theory]
    [InlineData("en", "Appearance")]
    [InlineData("cy", "Appearance")]
    [InlineData("es", "Appearance")]
    [InlineData("bg", "Appearance")]
    [InlineData("en", "ThemeLight")]
    [InlineData("cy", "ThemeDark")]
    [InlineData("es", "AppearanceHint")]
    [InlineData("bg", "AppearanceSaved")]
    [InlineData("en", "View")]
    [InlineData("cy", "View")]
    [InlineData("es", "View")]
    [InlineData("bg", "View")]
    [InlineData("en", "NewPupil")]
    [InlineData("cy", "NewPupil")]
    [InlineData("es", "NewPupil")]
    [InlineData("bg", "NewPupil")]
    public void Appearance_strings_localise_for_launch_languages(string culture, string key)
    {
        var options = Options.Create(new LocalizationOptions());
        var factory = new ResourceManagerStringLocalizerFactory(options, NullLoggerFactory.Instance);
        var localizer = factory.Create(typeof(UiStrings));
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            var value = localizer[key];
            Assert.False(value.ResourceNotFound, $"Missing {key} for {culture}");
            Assert.False(string.IsNullOrWhiteSpace(value.Value));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
