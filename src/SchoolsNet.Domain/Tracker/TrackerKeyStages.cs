namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-01: primary key stages covered by PASS Tracker.</summary>
public static class TrackerKeyStages
{
    public const string Eyfs = "eyfs";
    public const string KeyStage1 = "ks1";
    public const string KeyStage2 = "ks2";

    public static readonly IReadOnlyList<string> All = [Eyfs, KeyStage1, KeyStage2];

    public static bool IsValid(string keyStage) =>
        All.Contains(Normalise(keyStage), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string keyStage)
    {
        if (string.IsNullOrWhiteSpace(keyStage))
        {
            throw new ArgumentException("Key stage is required.", nameof(keyStage));
        }

        return keyStage.Trim().ToLowerInvariant();
    }
}
