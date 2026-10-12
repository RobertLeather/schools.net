using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Website;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase6UiStringTests
{
    [Theory]
    [InlineData("en", "NavCommunicate")]
    [InlineData("cy", "NavEvents")]
    [InlineData("es", "NavObserve")]
    [InlineData("bg", "NavMat")]
    [InlineData("en", "CommunicateTitle")]
    [InlineData("cy", "PreviewAudience")]
    [InlineData("es", "EventTypeParentsEvening")]
    [InlineData("bg", "ObserveRequiresImprovement")]
    [InlineData("en", "MatDashboardTitle")]
    [InlineData("cy", "TrustTotals")]
    [InlineData("es", "MessageSaved")]
    [InlineData("bg", "ObservationSaved")]
    public void Phase6_strings_localise_for_launch_languages(string culture, string key)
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
    public void Engagement_ui_keys_cover_channels_events_and_judgements()
    {
        Assert.Equal("ChannelEmail", EngagementUi.ChannelKey("email"));
        Assert.Equal("AudienceCustom", EngagementUi.AudienceTypeKey("custom"));
        Assert.Equal("EventTypeParentsEvening", EngagementUi.EventTypeKey("parents_evening"));
        Assert.Equal("ConsentGranted", EngagementUi.ConsentKey("granted"));
        Assert.Equal("ObserveRequiresImprovement", EngagementUi.JudgementKey("requires_improvement"));
        Assert.Equal("EventStatusScheduled", EngagementUi.EventStatusKey("scheduled"));
    }
}
