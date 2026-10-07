namespace SchoolsNet.Domain.Organisation;

public static class GroupTypes
{
    public const string Registration = "registration";
    public const string Teaching = "teaching";
    public const string Year = "year";

    public static readonly IReadOnlyList<string> All = [Registration, Teaching, Year];

    public static bool IsValid(string groupType) =>
        All.Contains(groupType, StringComparer.OrdinalIgnoreCase);
}
