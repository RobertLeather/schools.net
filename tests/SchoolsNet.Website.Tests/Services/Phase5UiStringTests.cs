using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase5UiStringTests
{
    [Theory]
    [InlineData("en", "NavAnalytics")]
    [InlineData("cy", "NavProgress")]
    [InlineData("es", "NavExams")]
    [InlineData("bg", "AnalyticsTitle")]
    [InlineData("en", "SefEvidence")]
    [InlineData("cy", "OpenIntervention")]
    [InlineData("es", "CurrentGrade")]
    [InlineData("bg", "QualificationALevel")]
    [InlineData("en", "NoSecondaryPupils")]
    [InlineData("cy", "ExamSaved")]
    [InlineData("es", "StatusWellBelow")]
    [InlineData("bg", "SefDevelopment")]
    public void Phase5_strings_localise_for_launch_languages(string culture, string key)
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
    public void Secondary_ui_keys_cover_subjects_grades_and_sef()
    {
        Assert.Equal("SubjectEnglish", SecondaryUi.SubjectKey("english"));
        Assert.Equal("SubjectMaths", SecondaryUi.SubjectKey("maths"));
        Assert.Equal("StatusWellBelow", SecondaryUi.StatusKey("well_below"));
        Assert.Equal("KeyStage4", SecondaryUi.KeyStageKey("ks4"));
        Assert.Equal("QualificationGcse", SecondaryUi.QualificationKey("gcse"));
        Assert.Equal("SefAreaForDevelopment", SecondaryUi.JudgementKey("area_for_development"));
        Assert.Equal("A*", SecondaryUi.FormatGrade("a*"));
        Assert.Contains("9", SecondaryUi.GradesFor("ks4"));
        Assert.Contains("a*", SecondaryUi.GradesFor("ks5"));
    }
}
