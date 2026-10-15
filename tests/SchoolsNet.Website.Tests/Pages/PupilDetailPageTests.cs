using System.Net;
using System.Net.Http;
using System.Text;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Website.Components.Pages;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Pages;

/// <summary>REC-12 / TEST-03: pupil detail identity card is two-column label/value rows.</summary>
public sealed class PupilDetailPageTests : BunitContext
{
    private static readonly Guid PupilId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    public PupilDetailPageTests()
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
            new HttpClient(new PupilDetailApiHandler()) { BaseAddress = new Uri("http://localhost:8080/") },
            sp.GetRequiredService<SessionState>()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Identity_card_shows_labels_left_of_values_and_keeps_sections_below()
    {
        var session = Services.GetRequiredService<SessionState>();
        session.ApplyLogin("sid", "oak", "a@b.c", "Ada", ["dsl"]);

        var cut = Render<PupilDetail>(ps => ps.Add(p => p.Id, PupilId));

        var rows = cut.FindAll("article.detail-card dl.detail-list .detail-list__row");
        Assert.Equal(10, rows.Count);

        AssertRow(rows[0], "Given name", "Ada");
        AssertRow(rows[1], "Family name", "Lovelace");
        AssertRow(rows[2], "Preferred name", "Ada");
        AssertRow(rows[3], "Date of birth", LocaleFormatter.FormatDate(new DateOnly(1815, 12, 10), session.Language));
        AssertRow(rows[4], "UPN", "A123456789012");
        AssertRow(rows[5], "Year group", "Year 3");
        AssertRow(rows[6], "Registration group", "3A");
        AssertRow(rows[7], "Status", "OnRoll");
        AssertRow(rows[8], "SEND flags", "EHCP");
        AssertRow(rows[9], "Safeguarding notes", "Watch");

        Assert.Contains("id=\"pupil-contacts-heading\"", cut.Markup);
        Assert.Contains("id=\"pupil-attendance-heading\"", cut.Markup);
        Assert.Contains("id=\"pupil-behaviour-heading\"", cut.Markup);
        Assert.Contains("id=\"pupil-safeguarding-heading\"", cut.Markup);
        Assert.Empty(cut.FindAll("article.detail-card dl.page-stack"));
        Assert.Empty(cut.FindAll("section[aria-labelledby=pupil-contacts-heading] dl.detail-list"));
    }

    [Fact]
    public void Identity_rows_share_new_pupil_editor_two_column_grid()
    {
        var css = File.ReadAllText(Path.Combine(RepoRoot(), "src", "SchoolsNet.Website", "wwwroot", "app.css"));

        Assert.Contains(".pupil-editor .form-field,\n.pupil-editor .pupil-editor__row,\n.detail-list__row {", css.Replace("\r\n", "\n"));
        Assert.Contains("grid-template-columns: minmax(9rem, 14rem) minmax(0, 1fr)", css);
        Assert.Contains("@media (max-width: 480px)", css);
        Assert.Contains(".detail-list__row {\n        grid-template-columns: 1fr;", css.Replace("\r\n", "\n"));
    }

    private static void AssertRow(IElement row, string label, string value)
    {
        Assert.Equal("detail-list__row", row.ClassName);
        Assert.Equal("DT", row.Children[0].TagName);
        Assert.Equal("DD", row.Children[1].TagName);
        Assert.Equal(label, row.Children[0].TextContent.Trim());
        Assert.Equal(value, row.Children[1].TextContent.Trim());
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SchoolsNet.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not find SchoolsNet.slnx from " + AppContext.BaseDirectory);
    }

    private sealed class PupilDetailApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path switch
            {
                _ when path.EndsWith("/contacts", StringComparison.Ordinal) && path.Contains("/pupils/", StringComparison.Ordinal) =>
                    """[{"linkId":"bbbbbbbb-bbbb-cccc-dddd-eeeeeeeeeeee","contactId":"cccccccc-bbbb-cccc-dddd-eeeeeeeeeeee","givenName":"Annabella","familyName":"Milbanke","email":"a@b.c","relationship":"Mother","priority":1,"hasParentalResponsibility":true}]""",
                _ when path.EndsWith("/contacts", StringComparison.Ordinal) => "[]",
                _ when path.EndsWith("/attendance", StringComparison.Ordinal) =>
                    """{"pupilId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","presentSessions":18,"possibleSessions":20,"rate":0.9,"recentMarks":[]}""",
                _ when path.EndsWith("/behaviour", StringComparison.Ordinal) =>
                    """{"pupilId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","incidents":[]}""",
                _ when path.EndsWith("/safeguarding-context", StringComparison.Ordinal) =>
                    """{"pupilId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","givenName":"Ada","familyName":"Lovelace","sendPlans":[],"concerns":[],"attendance":{"pupilId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","presentSessions":18,"possibleSessions":20,"rate":0.9,"recentMarks":[]},"recentIncidents":[]}""",
                _ when path.Contains("/pupils/", StringComparison.Ordinal) =>
                    """{"id":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","givenName":"Ada","familyName":"Lovelace","preferredName":"Ada","dateOfBirth":"1815-12-10","upn":"A123456789012","yearId":"33333333-3333-3333-3333-333333333333","yearGroup":"Year 3","registrationGroup":"3A","status":"OnRoll","sendFlags":"EHCP","safeguardingNotes":"Watch"}""",
                _ => "[]"
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
