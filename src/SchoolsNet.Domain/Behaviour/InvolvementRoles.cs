namespace SchoolsNet.Domain.Behaviour;

public static class InvolvementRoles
{
    public const string Subject = "subject";
    public const string Victim = "victim";
    public const string Witness = "witness";

    public static readonly IReadOnlyList<string> All = [Subject, Victim, Witness];

    public static bool IsValid(string role) =>
        All.Contains(role, StringComparer.OrdinalIgnoreCase);
}
