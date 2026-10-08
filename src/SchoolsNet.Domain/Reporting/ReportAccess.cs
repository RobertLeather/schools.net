namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-04: role gates for running reports and including SEC-08 fields.</summary>
public static class ReportAccess
{
    public static bool CanRun(ReportDefinition definition, IEnumerable<string> roles) =>
        definition.IsAllowedFor(roles);

    public static bool CanIncludeSensitiveFields(ReportDefinition definition, bool callerCanSeeProtectedFields) =>
        definition.MayIncludeSensitiveFields && callerCanSeeProtectedFields;
}
