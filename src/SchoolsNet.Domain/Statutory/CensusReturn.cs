using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

/// <summary>STAT-01–05: School Census and SWF collect → validate → submit workspace.</summary>
public sealed class CensusReturn : AggregateRoot
{
    public string ReturnType { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public DateOnly CensusDate { get; private set; }
    public string Status { get; private set; } = CensusReturnStatuses.Draft;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CollectedAt { get; private set; }
    public DateTimeOffset? ValidatedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public string? SubmissionArtefact { get; private set; }

    private readonly List<CensusMember> _members = [];
    private readonly List<CensusOverride> _overrides = [];
    private readonly List<CensusValidationIssue> _issues = [];

    public IReadOnlyList<CensusMember> Members => _members;
    public IReadOnlyList<CensusOverride> Overrides => _overrides;
    public IReadOnlyList<CensusValidationIssue> Issues => _issues;

    private CensusReturn()
    {
    }

    private CensusReturn(
        Guid id,
        string returnType,
        string academicYear,
        DateOnly censusDate,
        Guid createdByUserId) : base(id)
    {
        ReturnType = returnType;
        AcademicYear = academicYear;
        CensusDate = censusDate;
        CreatedByUserId = createdByUserId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static CensusReturn Create(
        string returnType,
        string academicYear,
        DateOnly censusDate,
        Guid createdByUserId)
    {
        if (!CensusReturnTypes.IsValid(returnType))
        {
            throw new ArgumentException("Census type must be school_census or swf.", nameof(returnType));
        }

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user id is required.", nameof(createdByUserId));
        }

        return new CensusReturn(
            Guid.CreateVersion7(),
            CensusReturnTypes.Normalise(returnType),
            academicYear.Trim(),
            censusDate,
            createdByUserId);
    }

    public void CollectFrom(IReadOnlyList<CensusPupilSnapshot> pupils)
    {
        EnsureEditable();
        if (ReturnType != CensusReturnTypes.SchoolCensus)
        {
            throw new InvalidOperationException("Pupil snapshots can only be collected into a School Census.");
        }

        ArgumentNullException.ThrowIfNull(pupils);
        _members.Clear();
        _overrides.Clear();
        _issues.Clear();
        foreach (var snapshot in pupils)
        {
            _members.Add(CensusMember.FromPupil(Id, snapshot));
        }

        Status = CensusReturnStatuses.Collected;
        CollectedAt = DateTimeOffset.UtcNow;
        Raise(new CensusReturnCollected(Id, ReturnType, _members.Count));
    }

    public void CollectFrom(IReadOnlyList<CensusStaffSnapshot> staff)
    {
        EnsureEditable();
        if (ReturnType != CensusReturnTypes.SchoolWorkforce)
        {
            throw new InvalidOperationException("Staff snapshots can only be collected into a School Workforce Census.");
        }

        ArgumentNullException.ThrowIfNull(staff);
        _members.Clear();
        _overrides.Clear();
        _issues.Clear();
        foreach (var snapshot in staff)
        {
            _members.Add(CensusMember.FromStaff(Id, snapshot));
        }

        Status = CensusReturnStatuses.Collected;
        CollectedAt = DateTimeOffset.UtcNow;
        Raise(new CensusReturnCollected(Id, ReturnType, _members.Count));
    }

    public void OverrideField(
        Guid memberId,
        string fieldName,
        string? value,
        string reason,
        Guid userId)
    {
        EnsureEditable();
        var member = _members.FirstOrDefault(m => m.Id == memberId)
            ?? throw new InvalidOperationException("Census member was not found.");

        var previous = member.GetEffective(fieldName, _overrides);
        var record = CensusOverride.Create(Id, memberId, fieldName, previous, value, reason, userId);
        _overrides.Add(record);
        member.ApplyOverride(fieldName, value);
        Status = CensusReturnStatuses.Collected;
        ValidatedAt = null;
        _issues.Clear();
        Raise(new CensusFieldOverridden(Id, memberId, record.FieldName, previous, value, userId));
    }

    public void ApplyValidation(IReadOnlyList<CensusValidationIssue> issues)
    {
        EnsureEditable();
        ArgumentNullException.ThrowIfNull(issues);
        _issues.Clear();
        _issues.AddRange(issues);
        Status = CensusReturnStatuses.Validated;
        ValidatedAt = DateTimeOffset.UtcNow;
        var errors = _issues.Count(i => i.Severity == CensusSeverities.Error);
        var warnings = _issues.Count(i => i.Severity == CensusSeverities.Warning);
        Raise(new CensusReturnValidated(Id, errors, warnings));
    }

    public void Submit(string artefactXml, Guid userId)
    {
        if (Status != CensusReturnStatuses.Validated)
        {
            throw new InvalidOperationException("A census return must be validated before submit.");
        }

        if (_issues.Any(i => i.Severity == CensusSeverities.Error))
        {
            throw new InvalidOperationException("A census return with validation errors cannot be submitted.");
        }

        if (string.IsNullOrWhiteSpace(artefactXml))
        {
            throw new ArgumentException("Submission artefact is required.", nameof(artefactXml));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Submitted-by user id is required.", nameof(userId));
        }

        SubmissionArtefact = artefactXml;
        Status = CensusReturnStatuses.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
        SubmittedByUserId = userId;
        Raise(new CensusReturnSubmitted(Id, ReturnType));
    }

    public void Hydrate(
        IEnumerable<CensusMember> members,
        IEnumerable<CensusOverride> overrides,
        IEnumerable<CensusValidationIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(members);
        ArgumentNullException.ThrowIfNull(overrides);
        ArgumentNullException.ThrowIfNull(issues);
        _members.Clear();
        _members.AddRange(members);
        _overrides.Clear();
        _overrides.AddRange(overrides);
        _issues.Clear();
        _issues.AddRange(issues);
    }

    private void EnsureEditable()
    {
        if (Status == CensusReturnStatuses.Submitted)
        {
            throw new InvalidOperationException("A submitted census return cannot be changed.");
        }
    }
}
