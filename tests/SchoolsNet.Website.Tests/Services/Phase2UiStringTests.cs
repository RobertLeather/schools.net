using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase2UiStringTests
{
    [Theory]
    [InlineData("en", "NavMeals")]
    [InlineData("cy", "NavMeals")]
    [InlineData("es", "NavMeals")]
    [InlineData("bg", "NavMeals")]
    [InlineData("en", "NavReturns")]
    [InlineData("cy", "CreateCensus")]
    [InlineData("es", "RecordAssessment")]
    [InlineData("bg", "ExportCtf")]
    [InlineData("en", "S2SNotConfigured")]
    [InlineData("cy", "S2SNotConfigured")]
    [InlineData("es", "S2SNotConfigured")]
    [InlineData("bg", "S2SNotConfigured")]
    public void Phase2_strings_localise_for_launch_languages(string culture, string key)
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
