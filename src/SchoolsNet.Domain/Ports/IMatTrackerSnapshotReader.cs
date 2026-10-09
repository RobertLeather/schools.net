using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Domain.Ports;

/// <summary>
/// ROLE-04: authorised MAT aggregate path for PASS Tracker. Implementations open each
/// school database listed for the MAT and return counts only (no pupil names).
/// </summary>
public interface IMatTrackerSnapshotReader
{
    Task<IReadOnlyList<SchoolTrackerSnapshot>> ReadAsync(
        Guid matId,
        string academicYear,
        string term,
        CancellationToken cancellationToken = default);
}
