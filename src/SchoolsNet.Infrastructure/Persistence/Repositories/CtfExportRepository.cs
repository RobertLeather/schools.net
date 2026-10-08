using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class CtfExportRepository : ICtfExportRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public CtfExportRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<CtfExport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.CtfExports.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CtfExport>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.CtfExports.OrderByDescending(e => e.GeneratedAt).ToListAsync(cancellationToken);

    public async Task AddAsync(CtfExport export, CancellationToken cancellationToken = default)
    {
        Db.CtfExports.Add(export);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
