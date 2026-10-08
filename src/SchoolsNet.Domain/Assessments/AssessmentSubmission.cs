using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Assessments;

/// <summary>ASM-02: export/submit path for stored statutory assessment results.</summary>
public sealed class AssessmentSubmission : AggregateRoot
{
    public string AssessmentType { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public string Status { get; private set; } = AssessmentSubmissionStatuses.Draft;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ValidatedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public string? SubmissionArtefact { get; private set; }

    private readonly List<AssessmentSubmissionItem> _items = [];
    private readonly List<AssessmentValidationIssue> _issues = [];

    public IReadOnlyList<AssessmentSubmissionItem> Items => _items;
    public IReadOnlyList<AssessmentValidationIssue> Issues => _issues;

    private AssessmentSubmission()
    {
    }

    private AssessmentSubmission(
        Guid id,
        string assessmentType,
        string academicYear,
        Guid createdByUserId) : base(id)
    {
        AssessmentType = assessmentType;
        AcademicYear = academicYear;
        CreatedByUserId = createdByUserId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static AssessmentSubmission Create(
        string assessmentType,
        string academicYear,
        IEnumerable<Guid> resultIds,
        Guid createdByUserId)
    {
        if (!StatutoryAssessmentTypes.IsValid(assessmentType))
        {
            throw new ArgumentException("Assessment type is not recognised.", nameof(assessmentType));
        }

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user id is required.", nameof(createdByUserId));
        }

        ArgumentNullException.ThrowIfNull(resultIds);
        var submission = new AssessmentSubmission(
            Guid.CreateVersion7(),
            StatutoryAssessmentTypes.Normalise(assessmentType),
            academicYear.Trim(),
            createdByUserId);

        var seen = new HashSet<Guid>();
        foreach (var resultId in resultIds)
        {
            if (resultId == Guid.Empty || !seen.Add(resultId))
            {
                continue;
            }

            submission._items.Add(AssessmentSubmissionItem.Create(submission.Id, resultId));
        }

        if (submission._items.Count == 0)
        {
            throw new ArgumentException("At least one assessment result is required.", nameof(resultIds));
        }

        return submission;
    }

    public void ApplyValidation(IReadOnlyList<AssessmentValidationIssue> issues)
    {
        EnsureEditable();
        ArgumentNullException.ThrowIfNull(issues);
        _issues.Clear();
        _issues.AddRange(issues);
        Status = AssessmentSubmissionStatuses.Validated;
        ValidatedAt = DateTimeOffset.UtcNow;
    }

    public void Submit(string artefactXml, Guid userId)
    {
        if (Status != AssessmentSubmissionStatuses.Validated)
        {
            throw new InvalidOperationException("An assessment submission must be validated before submit.");
        }

        if (_issues.Any(i => i.Severity == CensusSeverities.Error))
        {
            throw new InvalidOperationException("An assessment submission with validation errors cannot be submitted.");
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
        Status = AssessmentSubmissionStatuses.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
        SubmittedByUserId = userId;
        Raise(new AssessmentSubmissionSubmitted(Id, AssessmentType, AcademicYear));
    }

    public void Hydrate(
        IEnumerable<AssessmentSubmissionItem> items,
        IEnumerable<AssessmentValidationIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(issues);
        _items.Clear();
        _items.AddRange(items);
        _issues.Clear();
        _issues.AddRange(issues);
    }

    private void EnsureEditable()
    {
        if (Status == AssessmentSubmissionStatuses.Submitted)
        {
            throw new InvalidOperationException("A submitted assessment package cannot be changed.");
        }
    }
}
