using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase1UiStringTests
{
    [Theory]
    [InlineData("en", "NavAttendance")]
    [InlineData("cy", "NavAttendance")]
    [InlineData("es", "NavAttendance")]
    [InlineData("bg", "NavAttendance")]
    [InlineData("en", "NavBehaviour")]
    [InlineData("cy", "TakeRegister")]
    [InlineData("es", "LogIncident")]
    [InlineData("bg", "SafeguardingContext")]
    public void Phase1_strings_localise_for_launch_languages(string culture, string key)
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
    public void Session_exposes_protected_field_visibility()
    {
        var session = new SessionState { Roles = ["teacher"] };
        Assert.False(session.CanSeeProtectedFields);

        session.Roles = ["dsl"];
        Assert.True(session.CanSeeProtectedFields);
    }
}
