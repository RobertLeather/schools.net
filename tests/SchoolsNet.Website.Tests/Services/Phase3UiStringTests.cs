using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase3UiStringTests
{
    [Theory]
    [InlineData("en", "NavReports")]
    [InlineData("cy", "NavReports")]
    [InlineData("es", "NavReports")]
    [InlineData("bg", "NavReports")]
    [InlineData("en", "ReportAttendance")]
    [InlineData("cy", "ReportSltSummary")]
    [InlineData("es", "ExportCsv")]
    [InlineData("bg", "ReportMatSummary")]
    [InlineData("en", "IncludedSensitiveFields")]
    [InlineData("cy", "IncludedSensitiveFields")]
    [InlineData("es", "IncludedSensitiveFields")]
    [InlineData("bg", "IncludedSensitiveFields")]
    public void Phase3_strings_localise_for_launch_languages(string culture, string key)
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

    [Fact]
    public void Report_title_keys_cover_catalog_ids()
    {
        Assert.Equal("ReportAttendance", ReportUi.TitleKey("attendance"));
        Assert.Equal("ReportMatSummary", ReportUi.TitleKey("mat-summary"));
        Assert.Equal("DecisionReports", ReportUi.CategoryKey("decision"));
        Assert.Equal("OperationalReports", ReportUi.CategoryKey("operational"));
    }
}
