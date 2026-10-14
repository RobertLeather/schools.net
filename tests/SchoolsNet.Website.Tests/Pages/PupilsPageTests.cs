using System.Net;
using System.Net.Http;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Website.Components.Pages;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Pages;

public sealed class PupilsPageTests : BunitContext
{
    public PupilsPageTests()
    {
        Services.AddLocalization();
        Services.AddSingleton<SessionState>();
        Services.AddSingleton<IHttpContextAccessor>(_ => new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        });
        Services.AddSingleton<LanguageService>();
        Services.AddSingleton<ThemeService>();
        Services.AddSingleton(sp => new ApiClient(
            new HttpClient(new PupilsApiHandler()) { BaseAddress = new Uri("http://localhost:8080/") },
            sp.GetRequiredService<SessionState>()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Pupils_table_first_column_is_view_button_to_detail()
    {
        var session = Services.GetRequiredService<SessionState>();
        session.ApplyLogin("sid", "oak", "a@b.c", "Ada", ["teacher"]);

        var cut = Render<Pupils>();

        var view = cut.Find("table.data-table tbody tr td:first-child a.btn");
        Assert.Equal("View", view.TextContent.Trim());
        Assert.Equal("/mis/pupils/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", view.GetAttribute("href"));
        Assert.Equal("Given name", cut.Find("table.data-table thead th:nth-child(2)").TextContent.Trim());
        Assert.DoesNotContain("<a href=\"/mis/pupils/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee\">Ada</a>", cut.Markup);
        var create = cut.Find("a.btn-primary[href='/mis/pupils/new']");
        Assert.Equal("New Pupil", create.TextContent.Trim());
    }

    private sealed class PupilsApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            const string json =
                """[{"id":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","givenName":"Ada","familyName":"Lovelace","status":"OnRoll","yearGroup":"5","registrationGroup":"5A"}]""";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
