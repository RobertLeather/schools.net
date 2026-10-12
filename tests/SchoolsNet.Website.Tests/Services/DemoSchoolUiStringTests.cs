using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website;

namespace SchoolsNet.Website.Tests.Services;

public sealed class DemoSchoolUiStringTests
{
    [Theory]
    [InlineData("en", "SchoolName")]
    [InlineData("cy", "SchoolTagline")]
    [InlineData("es", "WelcomeHeading")]
    [InlineData("bg", "LatestNews")]
    [InlineData("en", "DismissNotice")]
    [InlineData("cy", "QuickLetters")]
    [InlineData("es", "EventInDays")]
    [InlineData("bg", "HeroImageAlt")]
    [InlineData("en", "MottoCare")]
    [InlineData("cy", "TermStarts")]
    [InlineData("es", "FooterSafeguarding")]
    [InlineData("bg", "NewsCelebrations")]
    public void Demo_school_strings_localise_for_launch_languages(string culture, string key)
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
