using SchoolsNet.Domain.Analytics;

namespace SchoolsNet.Domain.Ports;

public interface ISefEvidenceRepository
{
    Task<IReadOnlyList<SefEvidence>> ListAsync(string academicYear, CancellationToken cancellationToken = default);

    Task AddAsync(SefEvidence evidence, CancellationToken cancellationToken = default);
}
