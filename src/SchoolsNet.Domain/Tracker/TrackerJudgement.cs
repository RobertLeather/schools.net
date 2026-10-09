using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-01 / PT-04: one pupil × subject × term judgement in PASS Tracker.</summary>
public sealed class TrackerJudgement : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string Subject { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public string Term { get; private set; } = null!;
    public string Outcome { get; private set; } = null!;
    public string Source { get; private set; } = null!;
    public Guid? StatutoryResultId { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private TrackerJudgement()
    {
    }

    private TrackerJudgement(
        Guid id,
        Guid pupilId,
        string subject,
        string academicYear,
        string term,
        string outcome,
        string source,
        Guid? statutoryResultId,
        Guid recordedByUserId) : base(id)
    {
        PupilId = pupilId;
        Subject = subject;
        AcademicYear = academicYear;
        Term = term;
        Outcome = outcome;
        Source = source;
        StatutoryResultId = statutoryResultId;
        RecordedByUserId = recordedByUserId;
        var now = DateTimeOffset.UtcNow;
        RecordedAt = now;
        UpdatedAt = now;
    }

    public static TrackerJudgement Record(
        Guid pupilId,
        string subject,
        string academicYear,
        string term,
        string outcome,
        string source,
        Guid recordedByUserId,
        Guid? statutoryResultId = null)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        var normalisedSubject = TrackerSubjects.Normalise(subject);
        if (!TrackerSubjects.IsValid(normalisedSubject))
        {
            throw new ArgumentException("Subject is not recognised.", nameof(subject));
        }

        var normalisedTerm = TrackerTerms.Normalise(term);
        if (!TrackerTerms.IsValid(normalisedTerm))
        {
            throw new ArgumentException("Term is not recognised.", nameof(term));
        }

        var normalisedOutcome = TrackerOutcomes.Normalise(outcome);
        if (!TrackerOutcomes.IsValid(normalisedOutcome))
        {
            throw new ArgumentException("Outcome is not recognised.", nameof(outcome));
        }

        var normalisedSource = TrackerSources.Normalise(source);
        if (!TrackerSources.IsValid(normalisedSource))
        {
            throw new ArgumentException("Source is not recognised.", nameof(source));
        }

        if (normalisedSource == TrackerSources.Statutory && statutoryResultId is null)
        {
            throw new ArgumentException("Statutory feed judgements require a source result id.", nameof(statutoryResultId));
        }

        var judgement = new TrackerJudgement(
            Guid.CreateVersion7(),
            pupilId,
            normalisedSubject,
            academicYear.Trim(),
            normalisedTerm,
            normalisedOutcome,
            normalisedSource,
            statutoryResultId,
            recordedByUserId);

        judgement.Raise(new TrackerJudgementRecorded(
            judgement.Id,
            pupilId,
            judgement.Subject,
            judgement.AcademicYear,
            judgement.Term,
            judgement.Source));
        return judgement;
    }

    public void UpdateOutcome(string outcome, string source, Guid recordedByUserId, Guid? statutoryResultId = null)
    {
        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        var normalisedOutcome = TrackerOutcomes.Normalise(outcome);
        if (!TrackerOutcomes.IsValid(normalisedOutcome))
        {
            throw new ArgumentException("Outcome is not recognised.", nameof(outcome));
        }

        var normalisedSource = TrackerSources.Normalise(source);
        if (!TrackerSources.IsValid(normalisedSource))
        {
            throw new ArgumentException("Source is not recognised.", nameof(source));
        }

        if (Source == TrackerSources.Formative && normalisedSource == TrackerSources.Statutory)
        {
            throw new InvalidOperationException("A formative judgement is not overwritten by the MIS assessment feed.");
        }

        Outcome = normalisedOutcome;
        Source = normalisedSource;
        StatutoryResultId = normalisedSource == TrackerSources.Statutory ? statutoryResultId : null;
        RecordedByUserId = recordedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new TrackerJudgementUpdated(Id, PupilId, Subject, Outcome, Source));
    }

    public bool IsGap => TrackerOutcomes.IsBelowExpected(Outcome);
}
