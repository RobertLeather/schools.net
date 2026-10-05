using System.Globalization;

namespace SchoolsNet.Website.Services;

/// <summary>I18N-06: display dates and numbers in the selected culture; storage stays culture-neutral.</summary>
public static class LocaleFormatter
{
    public static string FormatDate(DateOnly? date, string culture)
    {
        if (date is null)
        {
            return "—";
        }

        return date.Value.ToString("d", CultureInfo.GetCultureInfo(Normalise(culture)));
    }

    public static string FormatDateTime(DateTimeOffset? value, string culture)
    {
        if (value is null)
        {
            return "—";
        }

        return value.Value.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo(Normalise(culture)));
    }

    public static string FormatNumber(int value, string culture) =>
        value.ToString("N0", CultureInfo.GetCultureInfo(Normalise(culture)));

    private static string Normalise(string? culture) =>
        string.IsNullOrWhiteSpace(culture) ? "en" : culture;
}
