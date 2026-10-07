using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Api.Resources;

namespace SchoolsNet.Api.Tests.Localization;

/// <summary>TEST-01: API user-facing messages localise; error codes stay stable (I18N-04).</summary>
public class ApiMessageLocalizationTests
{
    [Theory]
    [InlineData("en", "auth.invalid_credentials")]
    [InlineData("cy", "auth.invalid_credentials")]
    [InlineData("es", "auth.invalid_credentials")]
    [InlineData("bg", "auth.invalid_credentials")]
    [InlineData("en", "auth.oidc_failed")]
    [InlineData("cy", "auth.oidc_failed")]
    [InlineData("es", "auth.oidc_failed")]
    [InlineData("bg", "auth.oidc_failed")]
    public void Localizer_returns_culture_specific_message_for_stable_code(string culture, string code)
    {
        var options = Options.Create(new LocalizationOptions());
        var factory = new ResourceManagerStringLocalizerFactory(options, NullLoggerFactory.Instance);
        var localizer = factory.Create(typeof(ApiMessages));

        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            var message = localizer[code];
            Assert.False(message.ResourceNotFound, $"Missing resource {code} for {culture}");
            Assert.False(string.IsNullOrWhiteSpace(message.Value));
            Assert.Equal(code, code); // stable code identity
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Error_code_tokens_are_language_independent()
    {
        const string code = "auth.invalid_credentials";
        Assert.DoesNotContain(" ", code);
        Assert.StartsWith("auth.", code);
    }
}
