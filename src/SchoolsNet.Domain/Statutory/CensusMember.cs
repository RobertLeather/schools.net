using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

public sealed class CensusMember : Entity
{
    public Guid CensusReturnId { get; private set; }
    public string SourceEntityType { get; private set; } = null!;
    public Guid SourceEntityId { get; private set; }
    public string GivenName { get; private set; } = null!;
    public string FamilyName { get; private set; } = null!;
    public string? Upn { get; private set; }
    public string? DateOfBirth { get; private set; }
    public string? YearGroup { get; private set; }
    public string? RegistrationGroup { get; private set; }
    public string? Status { get; private set; }
    public string? FsmEligibility { get; private set; }
    public string? SessionsPossible { get; private set; }
    public string? SessionsAttended { get; private set; }
    public string? SendProvision { get; private set; }
    public string? StaffCode { get; private set; }
    public string? StartDate { get; private set; }
    public string? EmploymentStatus { get; private set; }
    public string? Email { get; private set; }

    private CensusMember()
    {
    }

    private CensusMember(
        Guid id,
        Guid censusReturnId,
        string sourceEntityType,
        Guid sourceEntityId) : base(id)
    {
        CensusReturnId = censusReturnId;
        SourceEntityType = sourceEntityType;
        SourceEntityId = sourceEntityId;
        GivenName = string.Empty;
        FamilyName = string.Empty;
    }

    public static CensusMember FromPupil(Guid censusReturnId, CensusPupilSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var member = new CensusMember(
            Guid.CreateVersion7(),
            censusReturnId,
            CensusSourceEntityTypes.Pupil,
            snapshot.PupilId)
        {
            GivenName = snapshot.GivenName,
            FamilyName = snapshot.FamilyName,
            Upn = NullIfBlank(snapshot.Upn),
            DateOfBirth = snapshot.DateOfBirth?.ToString("yyyy-MM-dd"),
            YearGroup = NullIfBlank(snapshot.YearGroup),
            RegistrationGroup = NullIfBlank(snapshot.RegistrationGroup),
            Status = NullIfBlank(snapshot.Status),
            FsmEligibility = NullIfBlank(snapshot.FsmEligibility),
            SessionsPossible = snapshot.SessionsPossible.ToString(),
            SessionsAttended = snapshot.SessionsAttended.ToString(),
            SendProvision = NullIfBlank(snapshot.SendProvision)
        };
        return member;
    }

    public static CensusMember FromStaff(Guid censusReturnId, CensusStaffSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new CensusMember(
            Guid.CreateVersion7(),
            censusReturnId,
            CensusSourceEntityTypes.Staff,
            snapshot.StaffId)
        {
            GivenName = snapshot.GivenName,
            FamilyName = snapshot.FamilyName,
            StaffCode = NullIfBlank(snapshot.StaffCode),
            StartDate = snapshot.StartDate?.ToString("yyyy-MM-dd"),
            EmploymentStatus = NullIfBlank(snapshot.EmploymentStatus),
            Email = NullIfBlank(snapshot.Email)
        };
    }

    public string? GetSource(string fieldName) => CensusFieldNames.Normalise(fieldName) switch
    {
        CensusFieldNames.GivenName => GivenName,
        CensusFieldNames.FamilyName => FamilyName,
        CensusFieldNames.Upn => Upn,
        CensusFieldNames.DateOfBirth => DateOfBirth,
        CensusFieldNames.YearGroup => YearGroup,
        CensusFieldNames.RegistrationGroup => RegistrationGroup,
        CensusFieldNames.Status => Status,
        CensusFieldNames.FsmEligibility => FsmEligibility,
        CensusFieldNames.SessionsPossible => SessionsPossible,
        CensusFieldNames.SessionsAttended => SessionsAttended,
        CensusFieldNames.SendProvision => SendProvision,
        CensusFieldNames.StaffCode => StaffCode,
        CensusFieldNames.StartDate => StartDate,
        CensusFieldNames.EmploymentStatus => EmploymentStatus,
        CensusFieldNames.Email => Email,
        _ => null
    };

    public string? GetEffective(string fieldName, IEnumerable<CensusOverride> overrides)
    {
        var normalised = CensusFieldNames.Normalise(fieldName);
        var latest = overrides
            .Where(o => o.MemberId == Id && o.FieldName == normalised)
            .OrderByDescending(o => o.RecordedAt)
            .FirstOrDefault();
        return latest is null ? GetSource(normalised) : latest.OverrideValue;
    }

    public void ApplyOverride(string fieldName, string? value)
    {
        switch (CensusFieldNames.Normalise(fieldName))
        {
            case CensusFieldNames.GivenName:
                GivenName = value ?? string.Empty;
                break;
            case CensusFieldNames.FamilyName:
                FamilyName = value ?? string.Empty;
                break;
            case CensusFieldNames.Upn:
                Upn = NullIfBlank(value);
                break;
            case CensusFieldNames.DateOfBirth:
                DateOfBirth = NullIfBlank(value);
                break;
            case CensusFieldNames.YearGroup:
                YearGroup = NullIfBlank(value);
                break;
            case CensusFieldNames.RegistrationGroup:
                RegistrationGroup = NullIfBlank(value);
                break;
            case CensusFieldNames.Status:
                Status = NullIfBlank(value);
                break;
            case CensusFieldNames.FsmEligibility:
                FsmEligibility = NullIfBlank(value);
                break;
            case CensusFieldNames.SessionsPossible:
                SessionsPossible = NullIfBlank(value);
                break;
            case CensusFieldNames.SessionsAttended:
                SessionsAttended = NullIfBlank(value);
                break;
            case CensusFieldNames.SendProvision:
                SendProvision = NullIfBlank(value);
                break;
            case CensusFieldNames.StaffCode:
                StaffCode = NullIfBlank(value);
                break;
            case CensusFieldNames.StartDate:
                StartDate = NullIfBlank(value);
                break;
            case CensusFieldNames.EmploymentStatus:
                EmploymentStatus = NullIfBlank(value);
                break;
            case CensusFieldNames.Email:
                Email = NullIfBlank(value);
                break;
        }
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
