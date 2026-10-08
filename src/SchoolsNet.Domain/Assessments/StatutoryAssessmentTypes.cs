namespace SchoolsNet.Domain.Assessments;

public static class StatutoryAssessmentTypes
{
    public const string Phonics = "phonics";
    public const string Eyfs = "eyfs";
    public const string KeyStage1 = "ks1";
    public const string KeyStage2 = "ks2";

    public static readonly IReadOnlyList<string> All = [Phonics, Eyfs, KeyStage1, KeyStage2];

    public static bool IsValid(string type) =>
        All.Contains(Normalise(type), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException("Assessment type is required.", nameof(type));
        }

        return type.Trim().ToLowerInvariant();
    }
}
