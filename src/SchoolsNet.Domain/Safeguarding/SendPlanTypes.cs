namespace SchoolsNet.Domain.Safeguarding;

public static class SendPlanTypes
{
    public const string SenSupport = "sen_support";
    public const string Ehcp = "ehcp";

    public static readonly IReadOnlyList<string> All = [SenSupport, Ehcp];

    public static bool IsValid(string planType) =>
        All.Contains(planType, StringComparer.OrdinalIgnoreCase);
}
