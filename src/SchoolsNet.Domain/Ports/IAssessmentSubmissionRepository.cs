using SchoolsNet.Domain.Assessments;

namespace SchoolsNet.Domain.Ports;

public interface IAssessmentSubmissionRepository
{
    Task<AssessmentSubmission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssessmentSubmission>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(AssessmentSubmission submission, CancellationToken cancellationToken = default);

    Task UpdateAsync(AssessmentSubmission submission, CancellationToken cancellationToken = default);
}
