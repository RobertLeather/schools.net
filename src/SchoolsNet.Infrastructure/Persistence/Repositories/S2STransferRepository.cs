using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class S2STransferRepository : IS2STransferRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public S2STransferRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<IReadOnlyList<S2STransfer>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.S2STransfers.OrderByDescending(t => t.SentAt).ToListAsync(cancellationToken);

    public async Task AddAsync(S2STransfer transfer, CancellationToken cancellationToken = default)
    {
        Db.S2STransfers.Add(transfer);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
