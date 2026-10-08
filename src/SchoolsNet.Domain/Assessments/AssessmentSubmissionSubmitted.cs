using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Assessments;

public sealed record AssessmentSubmissionSubmitted(Guid SubmissionId, string AssessmentType, string AcademicYear)
    : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
