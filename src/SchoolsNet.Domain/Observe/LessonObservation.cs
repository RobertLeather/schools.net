using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Observe;

/// <summary>OBS-01: a lesson observation linked to an improvement priority.</summary>
public sealed class LessonObservation : AggregateRoot
{
    public Guid TeacherStaffId { get; private set; }
    public Guid ObserverUserId { get; private set; }
    public Guid ImprovementPriorityId { get; private set; }
    public DateTimeOffset ObservedAt { get; private set; }
    public string Subject { get; private set; } = null!;
    public string YearGroup { get; private set; } = null!;
    public string Judgement { get; private set; } = null!;
    public string Notes { get; private set; } = null!;
    public DateTimeOffset RecordedAt { get; private set; }

    private LessonObservation()
    {
    }

    private LessonObservation(
        Guid id,
        Guid teacherStaffId,
        Guid observerUserId,
        Guid improvementPriorityId,
        DateTimeOffset observedAt,
        string subject,
        string yearGroup,
        string judgement,
        string notes) : base(id)
    {
        TeacherStaffId = teacherStaffId;
        ObserverUserId = observerUserId;
        ImprovementPriorityId = improvementPriorityId;
        ObservedAt = observedAt;
        Subject = subject;
        YearGroup = yearGroup;
        Judgement = judgement;
        Notes = notes;
        RecordedAt = DateTimeOffset.UtcNow;
    }

    public static LessonObservation Record(
        Guid teacherStaffId,
        Guid observerUserId,
        Guid improvementPriorityId,
        DateTimeOffset observedAt,
        string subject,
        string yearGroup,
        string judgement,
        string notes)
    {
        if (teacherStaffId == Guid.Empty)
        {
            throw new ArgumentException("Teacher staff id is required.", nameof(teacherStaffId));
        }

        if (observerUserId == Guid.Empty)
        {
            throw new ArgumentException("Observer user id is required.", nameof(observerUserId));
        }

        if (improvementPriorityId == Guid.Empty)
        {
            throw new ArgumentException("Improvement priority id is required.", nameof(improvementPriorityId));
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Subject is required.", nameof(subject));
        }

        var trimmedSubject = subject.Trim();
        if (trimmedSubject.Length > 64)
        {
            throw new ArgumentException("Subject must be 64 characters or fewer.", nameof(subject));
        }

        if (string.IsNullOrWhiteSpace(yearGroup))
        {
            throw new ArgumentException("Year group is required.", nameof(yearGroup));
        }

        var trimmedYear = yearGroup.Trim();
        if (trimmedYear.Length > 16)
        {
            throw new ArgumentException("Year group must be 16 characters or fewer.", nameof(yearGroup));
        }

        var normalisedJudgement = ObservationJudgements.Normalise(judgement);
        if (!ObservationJudgements.IsValid(normalisedJudgement))
        {
            throw new ArgumentException("Judgement is not recognised.", nameof(judgement));
        }

        if (string.IsNullOrWhiteSpace(notes))
        {
            throw new ArgumentException("Notes are required.", nameof(notes));
        }

        var trimmedNotes = notes.Trim();
        if (trimmedNotes.Length > 4000)
        {
            throw new ArgumentException("Notes must be 4000 characters or fewer.", nameof(notes));
        }

        var observation = new LessonObservation(
            Guid.CreateVersion7(),
            teacherStaffId,
            observerUserId,
            improvementPriorityId,
            observedAt,
            trimmedSubject,
            trimmedYear,
            normalisedJudgement,
            trimmedNotes);
        observation.Raise(new LessonObservationRecorded(
            observation.Id,
            observation.TeacherStaffId,
            observation.ImprovementPriorityId,
            observation.Judgement));
        return observation;
    }
}

public static class ObservationJudgements
{
    public const string Outstanding = "outstanding";
    public const string Good = "good";
    public const string RequiresImprovement = "requires_improvement";
    public const string Inadequate = "inadequate";

    public static readonly IReadOnlyList<string> All =
        [Outstanding, Good, RequiresImprovement, Inadequate];

    public static bool IsValid(string judgement) =>
        All.Contains(Normalise(judgement), StringComparer.Ordinal);

    public static string Normalise(string judgement)
    {
        if (string.IsNullOrWhiteSpace(judgement))
        {
            throw new ArgumentException("Judgement is required.", nameof(judgement));
        }

        return judgement.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_") switch
        {
            "ri" or "requiresimprovement" => RequiresImprovement,
            "4" => Inadequate,
            "3" => RequiresImprovement,
            "2" => Good,
            "1" => Outstanding,
            var value => value
        };
    }
}

public sealed record LessonObservationRecorded(
    Guid ObservationId,
    Guid TeacherStaffId,
    Guid ImprovementPriorityId,
    string Judgement) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
