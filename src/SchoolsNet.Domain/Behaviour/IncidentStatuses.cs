namespace SchoolsNet.Domain.Behaviour;

public static class IncidentStatuses
{
    public const string Open = "open";
    public const string Closed = "closed";

    public static bool IsValid(string status) =>
        string.Equals(status, Open, StringComparison.OrdinalIgnoreCase)
        || string.Equals(status, Closed, StringComparison.OrdinalIgnoreCase);
}
