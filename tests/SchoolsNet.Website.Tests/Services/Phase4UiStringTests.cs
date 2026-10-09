using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase4UiStringTests
{
    [Theory]
    [InlineData("en", "NavTracker")]
    [InlineData("cy", "NavTracker")]
    [InlineData("es", "NavTracker")]
    [InlineData("bg", "NavTracker")]
    [InlineData("en", "RoleHomeTitle")]
    [InlineData("cy", "RoleViewSlt")]
    [InlineData("es", "IngestAssessments")]
    [InlineData("bg", "TrackerGaps")]
    [InlineData("en", "OutcomeExpected")]
    [InlineData("cy", "OpenClassTracker")]
    [InlineData("es", "TrustSchools")]
    [InlineData("bg", "RoleViewMat")]
    [InlineData("en", "MetricValue")]
    [InlineData("cy", "MetricValue")]
    [InlineData("es", "MetricValue")]
    [InlineData("bg", "MetricValue")]
    public void Phase4_strings_localise_for_launch_languages(string culture, string key)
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
    public void Tracker_ui_keys_cover_subjects_outcomes_and_roles()
    {
        Assert.Equal("SubjectReading", TrackerUi.SubjectKey("reading"));
        Assert.Equal("OutcomeWorkingTowards", TrackerUi.OutcomeKey("working_towards"));
        Assert.Equal("TermAutumn", TrackerUi.TermKey("autumn"));
        Assert.Equal("RoleViewTeacher", TrackerUi.RoleViewKey("teacher"));
        Assert.Equal("RoleViewMat", TrackerUi.RoleViewKey("mat"));
    }
}
