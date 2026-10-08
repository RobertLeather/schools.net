using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Reporting;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class ReportRunRepository : IReportRunRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public ReportRunRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task AddAsync(ReportRun run, CancellationToken cancellationToken = default)
    {
        Db.ReportRuns.Add(run);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReportRun>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
        await Db.ReportRuns
            .OrderByDescending(r => r.RunAt)
            .Take(take)
            .ToListAsync(cancellationToken);
}
