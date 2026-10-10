using SchoolsNet.Domain.Analytics;

namespace SchoolsNet.Domain.Ports;

public interface IAnalyticsInterventionRepository
{
    Task<AnalyticsIntervention?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AnalyticsIntervention?> FindOpenAsync(
        Guid pupilId,
        string subject,
        string academicYear,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AnalyticsIntervention>> ListAsync(
        string academicYear,
        string? status,
        CancellationToken cancellationToken = default);

    Task AddAsync(AnalyticsIntervention intervention, CancellationToken cancellationToken = default);

    Task UpdateAsync(AnalyticsIntervention intervention, CancellationToken cancellationToken = default);
}
