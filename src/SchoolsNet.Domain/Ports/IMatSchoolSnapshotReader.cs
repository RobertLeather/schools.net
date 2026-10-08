using SchoolsNet.Domain.Reporting;

namespace SchoolsNet.Domain.Ports;

/// <summary>
/// RPT-04: authorised MAT aggregate path. Implementations open each school database
/// listed for the MAT in the platform catalog and return counts/rates only.
/// </summary>
public interface IMatSchoolSnapshotReader
{
    Task<IReadOnlyList<SchoolAggregateSnapshot>> ReadAsync(
        Guid matId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);
}
