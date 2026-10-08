using SchoolsNet.Domain.Reporting;

namespace SchoolsNet.Domain.Ports;

public interface IReportRunRepository
{
    Task AddAsync(ReportRun run, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReportRun>> ListRecentAsync(int take, CancellationToken cancellationToken = default);
}
