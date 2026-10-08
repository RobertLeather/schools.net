using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Assessments;

/// <summary>ASM-01: statutory assessment result recorded once against a pupil.</summary>
public sealed class StatutoryAssessmentResult : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string AssessmentType { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public string Result { get; private set; } = null!;
    public DateOnly ResultDate { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private StatutoryAssessmentResult()
    {
    }

    private StatutoryAssessmentResult(
        Guid id,
        Guid pupilId,
        string assessmentType,
        string subject,
        string academicYear,
        string result,
        DateOnly resultDate,
        Guid recordedByUserId) : base(id)
    {
        PupilId = pupilId;
        AssessmentType = assessmentType;
        Subject = subject;
        AcademicYear = academicYear;
        Result = result;
        ResultDate = resultDate;
        RecordedByUserId = recordedByUserId;
        var now = DateTimeOffset.UtcNow;
        RecordedAt = now;
        UpdatedAt = now;
    }

    public static StatutoryAssessmentResult Record(
        Guid pupilId,
        string assessmentType,
        string subject,
        string academicYear,
        string result,
        DateOnly resultDate,
        Guid recordedByUserId)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (!StatutoryAssessmentTypes.IsValid(assessmentType))
        {
            throw new ArgumentException("Assessment type is not recognised.", nameof(assessmentType));
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Subject is required.", nameof(subject));
        }

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        if (string.IsNullOrWhiteSpace(result))
        {
            throw new ArgumentException("Result is required.", nameof(result));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        var recorded = new StatutoryAssessmentResult(
            Guid.CreateVersion7(),
            pupilId,
            StatutoryAssessmentTypes.Normalise(assessmentType),
            subject.Trim(),
            academicYear.Trim(),
            result.Trim(),
            resultDate,
            recordedByUserId);

        recorded.Raise(new StatutoryAssessmentRecorded(
            recorded.Id,
            pupilId,
            recorded.AssessmentType,
            recorded.Subject,
            recorded.AcademicYear));
        return recorded;
    }

    public void UpdateResult(string result, DateOnly resultDate, Guid recordedByUserId)
    {
        if (string.IsNullOrWhiteSpace(result))
        {
            throw new ArgumentException("Result is required.", nameof(result));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        Result = result.Trim();
        ResultDate = resultDate;
        RecordedByUserId = recordedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
