namespace SchoolsNet.Domain.Statutory;

/// <summary>STAT-02 / STAT-04: surface errors and warnings before submit.</summary>
public static class CensusValidator
{
    public static IReadOnlyList<CensusValidationIssue> Validate(CensusReturn census)
    {
        ArgumentNullException.ThrowIfNull(census);
        var issues = new List<CensusValidationIssue>();

        if (census.Members.Count == 0)
        {
            issues.Add(CensusValidationIssue.Create(
                census.Id,
                "CENSUS_EMPTY",
                CensusSeverities.Error,
                "Collect live MIS records before validating."));
            return issues;
        }

        if (census.ReturnType == CensusReturnTypes.SchoolCensus)
        {
            ValidateSchoolCensus(census, issues);
        }
        else
        {
            ValidateWorkforce(census, issues);
        }

        return issues;
    }

    private static void ValidateSchoolCensus(CensusReturn census, List<CensusValidationIssue> issues)
    {
        var seenUpn = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var member in census.Members)
        {
            var upn = member.GetEffective(CensusFieldNames.Upn, census.Overrides);
            if (string.IsNullOrWhiteSpace(upn))
            {
                issues.Add(Issue(census.Id, member.Id, "CENSUS_PUPIL_UPN", CensusSeverities.Error,
                    "Pupil is missing a UPN.", CensusFieldNames.Upn));
            }
            else if (!seenUpn.TryAdd(upn, member.Id))
            {
                issues.Add(Issue(census.Id, member.Id, "CENSUS_DUP_UPN", CensusSeverities.Error,
                    "UPN is used by more than one pupil.", CensusFieldNames.Upn));
            }

            if (string.IsNullOrWhiteSpace(member.GetEffective(CensusFieldNames.DateOfBirth, census.Overrides)))
            {
                issues.Add(Issue(census.Id, member.Id, "CENSUS_PUPIL_DOB", CensusSeverities.Error,
                    "Pupil is missing a date of birth.", CensusFieldNames.DateOfBirth));
            }

            if (string.IsNullOrWhiteSpace(member.GetEffective(CensusFieldNames.YearGroup, census.Overrides)))
            {
                issues.Add(Issue(census.Id, member.Id, "CENSUS_YEAR", CensusSeverities.Error,
                    "Pupil is missing a year group.", CensusFieldNames.YearGroup));
            }

            var fsm = member.GetEffective(CensusFieldNames.FsmEligibility, census.Overrides);
            if (string.IsNullOrWhiteSpace(fsm) || fsm == Meals.MealEligibilityStatuses.None)
            {
                issues.Add(Issue(census.Id, member.Id, "CENSUS_FSM", CensusSeverities.Warning,
                    "No FSM eligibility is recorded for this pupil.", CensusFieldNames.FsmEligibility));
            }

            if (!int.TryParse(member.GetEffective(CensusFieldNames.SessionsPossible, census.Overrides), out var possible)
                || possible <= 0)
            {
                issues.Add(Issue(census.Id, member.Id, "CENSUS_SESSIONS", CensusSeverities.Warning,
                    "No attendance sessions were collected for this pupil.", CensusFieldNames.SessionsPossible));
            }
        }
    }

    private static void ValidateWorkforce(CensusReturn census, List<CensusValidationIssue> issues)
    {
        var seenCodes = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var member in census.Members)
        {
            var staffCode = member.GetEffective(CensusFieldNames.StaffCode, census.Overrides);
            if (string.IsNullOrWhiteSpace(staffCode))
            {
                issues.Add(Issue(census.Id, member.Id, "SWF_STAFF_CODE", CensusSeverities.Error,
                    "Staff member is missing a staff code.", CensusFieldNames.StaffCode));
            }
            else if (!seenCodes.TryAdd(staffCode, member.Id))
            {
                issues.Add(Issue(census.Id, member.Id, "SWF_DUP_CODE", CensusSeverities.Error,
                    "Staff code is used by more than one staff member.", CensusFieldNames.StaffCode));
            }

            if (string.IsNullOrWhiteSpace(member.GetEffective(CensusFieldNames.StartDate, census.Overrides)))
            {
                issues.Add(Issue(census.Id, member.Id, "SWF_START_DATE", CensusSeverities.Error,
                    "Staff member is missing a start date.", CensusFieldNames.StartDate));
            }

            if (string.IsNullOrWhiteSpace(member.GetEffective(CensusFieldNames.EmploymentStatus, census.Overrides)))
            {
                issues.Add(Issue(census.Id, member.Id, "SWF_STATUS", CensusSeverities.Error,
                    "Staff member is missing an employment status.", CensusFieldNames.EmploymentStatus));
            }
        }
    }

    private static CensusValidationIssue Issue(
        Guid returnId,
        Guid memberId,
        string code,
        string severity,
        string message,
        string field) =>
        CensusValidationIssue.Create(returnId, code, severity, message, memberId, field);
}
