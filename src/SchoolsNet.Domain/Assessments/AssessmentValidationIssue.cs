using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Assessments;

public sealed class AssessmentValidationIssue : Entity
{
    public Guid SubmissionId { get; private set; }
    public Guid? ResultId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Severity { get; private set; } = "error";
    public string Message { get; private set; } = null!;

    private AssessmentValidationIssue()
    {
    }

    private AssessmentValidationIssue(
        Guid id,
        Guid submissionId,
        Guid? resultId,
        string code,
        string severity,
        string message) : base(id)
    {
        SubmissionId = submissionId;
        ResultId = resultId;
        Code = code;
        Severity = severity;
        Message = message;
    }

    public static AssessmentValidationIssue Create(
        Guid submissionId,
        string code,
        string severity,
        string message,
        Guid? resultId = null)
    {
        if (submissionId == Guid.Empty)
        {
            throw new ArgumentException("Submission id is required.", nameof(submissionId));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Issue code is required.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message is required.", nameof(message));
        }

        return new AssessmentValidationIssue(
            Guid.CreateVersion7(),
            submissionId,
            resultId,
            code.Trim(),
            severity.Trim().ToLowerInvariant(),
            message.Trim());
    }
}
