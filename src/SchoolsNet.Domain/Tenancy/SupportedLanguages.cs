namespace SchoolsNet.Domain.Tenancy;

/// <summary>
/// Launch languages (I18N-01) plus extension hook for later packs (I18N-05).
/// </summary>
public static class SupportedLanguages
{
    public static readonly IReadOnlyList<string> Launch = ["en", "cy", "es", "bg"];

    private static readonly HashSet<string> Registered = new(Launch, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyCollection<string> All => Registered.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();

    public static bool IsSupported(string culture) =>
        !string.IsNullOrWhiteSpace(culture) && Registered.Contains(culture.Trim());

    public static string Normalise(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return "en";
        }

        var trimmed = culture.Trim().ToLowerInvariant();
        var twoLetter = trimmed.Length >= 2 ? trimmed[..2] : trimmed;
        return IsSupported(twoLetter) ? twoLetter : "en";
    }

    /// <summary>Register an additional language pack without feature rewrites (I18N-05).</summary>
    public static void Register(string culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            throw new ArgumentException("Culture is required.", nameof(culture));
        }

        var twoLetter = culture.Trim().ToLowerInvariant();
        if (twoLetter.Length != 2)
        {
            throw new ArgumentException("Culture must be a two-letter ISO 639-1 code.", nameof(culture));
        }

        Registered.Add(twoLetter);
    }
}
