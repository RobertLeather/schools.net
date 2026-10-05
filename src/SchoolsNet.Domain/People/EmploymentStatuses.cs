namespace SchoolsNet.Domain.People;

public static class EmploymentStatuses
{
    public const string Active = "Active";
    public const string Left = "Left";
    public const string OnLeave = "OnLeave";

    public static IReadOnlyList<string> All { get; } = [Active, Left, OnLeave];
}
