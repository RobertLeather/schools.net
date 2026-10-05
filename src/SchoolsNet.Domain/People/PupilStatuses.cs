namespace SchoolsNet.Domain.People;

public static class PupilStatuses
{
    public const string Active = "Active";
    public const string Left = "Left";
    public const string Prospective = "Prospective";

    public static IReadOnlyList<string> All { get; } = [Active, Left, Prospective];
}
