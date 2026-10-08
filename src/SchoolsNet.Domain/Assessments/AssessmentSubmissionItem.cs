using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Assessments;

public sealed class AssessmentSubmissionItem : Entity
{
    public Guid SubmissionId { get; private set; }
    public Guid ResultId { get; private set; }

    private AssessmentSubmissionItem()
    {
    }

    private AssessmentSubmissionItem(Guid id, Guid submissionId, Guid resultId) : base(id)
    {
        SubmissionId = submissionId;
        ResultId = resultId;
    }

    public static AssessmentSubmissionItem Create(Guid submissionId, Guid resultId)
    {
        if (submissionId == Guid.Empty)
        {
            throw new ArgumentException("Submission id is required.", nameof(submissionId));
        }

        if (resultId == Guid.Empty)
        {
            throw new ArgumentException("Result id is required.", nameof(resultId));
        }

        return new AssessmentSubmissionItem(Guid.CreateVersion7(), submissionId, resultId);
    }
}
