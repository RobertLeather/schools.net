namespace SchoolsNet.Domain.Statutory;

public static class CensusReturnTypes
{
    public const string SchoolCensus = "school_census";
    public const string SchoolWorkforce = "swf";

    public static readonly IReadOnlyList<string> All = [SchoolCensus, SchoolWorkforce];

    public static bool IsValid(string type) =>
        All.Contains(Normalise(type), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException("Census type is required.", nameof(type));
        }

        return type.Trim().ToLowerInvariant();
    }
}
