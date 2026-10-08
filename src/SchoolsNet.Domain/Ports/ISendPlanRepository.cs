using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Domain.Ports;

public interface ISendPlanRepository
{
    Task<SendPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SendPlan>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SendPlan>> ListForPupilAsync(Guid pupilId, CancellationToken cancellationToken = default);

    Task AddAsync(SendPlan plan, CancellationToken cancellationToken = default);

    Task UpdateAsync(SendPlan plan, CancellationToken cancellationToken = default);
}
