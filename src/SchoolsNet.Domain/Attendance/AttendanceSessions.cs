namespace SchoolsNet.Domain.Attendance;

public static class AttendanceSessions
{
    public const string AM = "AM";
    public const string PM = "PM";

    public static readonly IReadOnlyList<string> All = [AM, PM];

    public static bool IsValid(string session) =>
        All.Contains(session, StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string session) => session.Trim().ToUpperInvariant();
}
