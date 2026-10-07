namespace SchoolsNet.Domain.Safeguarding;

public static class ConcernStatuses
{
    public const string Open = "open";
    public const string Closed = "closed";

    public static bool IsValid(string status) =>
        string.Equals(status, Open, StringComparison.OrdinalIgnoreCase)
        || string.Equals(status, Closed, StringComparison.OrdinalIgnoreCase);
}
