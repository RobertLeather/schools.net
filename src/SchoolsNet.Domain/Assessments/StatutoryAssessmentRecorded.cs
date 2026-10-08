using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Assessments;

public sealed record StatutoryAssessmentRecorded(
    Guid ResultId,
    Guid PupilId,
    string AssessmentType,
    string Subject,
    string AcademicYear) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
