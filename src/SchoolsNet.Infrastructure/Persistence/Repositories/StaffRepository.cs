using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class StaffRepository : IStaffRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public StaffRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<StaffMember?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Staff.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<StaffMember?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default) =>
        Db.Staff.FirstOrDefaultAsync(s => s.UserAccountId == userAccountId, cancellationToken);

    public async Task<IReadOnlyList<StaffMember>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.Staff.OrderBy(s => s.Name.FamilyName).ThenBy(s => s.Name.GivenName).ToListAsync(cancellationToken);

    public async Task AddAsync(StaffMember staffMember, CancellationToken cancellationToken = default)
    {
        Db.Staff.Add(staffMember);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(StaffMember staffMember, CancellationToken cancellationToken = default)
    {
        Db.Staff.Update(staffMember);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
