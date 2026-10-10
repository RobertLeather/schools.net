namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-01 / SECND-02: secondary key stages for analytics and in-year progress.</summary>
public static class SecondaryKeyStages
{
    public const string KeyStage3 = "ks3";
    public const string KeyStage4 = "ks4";
    public const string KeyStage5 = "ks5";

    public static readonly IReadOnlyList<string> All = [KeyStage3, KeyStage4, KeyStage5];

    public static bool IsValid(string keyStage) =>
        All.Contains(Normalise(keyStage), StringComparer.Ordinal);

    public static string Normalise(string keyStage)
    {
        if (string.IsNullOrWhiteSpace(keyStage))
        {
            throw new ArgumentException("Key stage is required.", nameof(keyStage));
        }

        return keyStage.Trim().ToLowerInvariant();
    }
}
