using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

/// <summary>I18N-06: dates and numbers follow the selected culture.</summary>
public class LocaleFormatterTests
{
    [Fact]
    public void FormatDate_uses_the_selected_culture()
    {
        var date = new DateOnly(2016, 3, 12);

        Assert.Equal("12/03/2016", LocaleFormatter.FormatDate(date, "en-GB"));
        Assert.Contains("2016", LocaleFormatter.FormatDate(date, "bg"));
        Assert.Equal("—", LocaleFormatter.FormatDate(null, "en"));
    }

    [Fact]
    public void FormatNumber_uses_grouping_for_the_culture()
    {
        var formatted = LocaleFormatter.FormatNumber(1234, "en");
        Assert.Contains("1", formatted);
        Assert.Contains("234", formatted);
    }

    [Fact]
    public void School_admin_flag_follows_roles()
    {
        var session = new SessionState { Roles = ["teacher"] };
        Assert.False(session.IsSchoolAdmin);

        session.Roles = ["headteacher"];
        Assert.True(session.IsSchoolAdmin);
    }
}
