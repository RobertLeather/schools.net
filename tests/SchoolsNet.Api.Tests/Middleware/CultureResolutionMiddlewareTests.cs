using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Moq;
using SchoolsNet.Api.Middleware;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Tests.Middleware;

public sealed class CultureResolutionMiddlewareTests
{
    [Fact]
    public async Task Culture_fallbacks_are_limited_to_languages_in_the_tenant_country()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var countryId = Guid.NewGuid();
            var language = Language.Create(countryId, "Español", "es");
            var repository = new Mock<ILanguageRepository>();
            repository
                .Setup(repo => repo.ListByCountryIdAsync(countryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<Language>)[language]);

            var user = new UserContext { PreferredLanguage = "en" };
            var tenant = new TenantContext
            {
                CountryId = countryId,
                DefaultLanguage = "bg"
            };
            var context = new DefaultHttpContext();
            context.Request.Headers.AcceptLanguage = "cy,es";

            var middleware = new CultureResolutionMiddleware(_ => Task.CompletedTask);
            await middleware.InvokeAsync(context, user, tenant, repository.Object);

            var requestCulture = context.Features.Get<IRequestCultureFeature>();
            Assert.NotNull(requestCulture);
            Assert.Equal("es", requestCulture.RequestCulture.UICulture.TwoLetterISOLanguageName);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
