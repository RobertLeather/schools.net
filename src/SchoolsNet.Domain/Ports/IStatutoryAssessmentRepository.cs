using SchoolsNet.Domain.Assessments;

namespace SchoolsNet.Domain.Ports;

public interface IStatutoryAssessmentRepository
{
    Task<StatutoryAssessmentResult?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<StatutoryAssessmentResult?> GetByKeyAsync(
        Guid pupilId,
        string assessmentType,
        string subject,
        string academicYear,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatutoryAssessmentResult>> ListAsync(
        Guid? pupilId,
        string? assessmentType,
        string? academicYear,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatutoryAssessmentResult>> ListByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    Task AddAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default);

    Task UpdateAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default);
}
