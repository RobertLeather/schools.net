namespace SchoolsNet.Domain.Reporting;

public static class ReportCategories
{
    public const string Operational = "operational";
    public const string Decision = "decision";

    public static bool IsValid(string category) =>
        string.Equals(category, Operational, StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, Decision, StringComparison.OrdinalIgnoreCase);

    public static string Normalise(string category)
    {
        if (!IsValid(category))
        {
            throw new ArgumentException("Report category must be operational or decision.", nameof(category));
        }

        return category.Trim().ToLowerInvariant();
    }
}
