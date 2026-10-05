using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Ports;

public interface IStaffRepository
{
    Task<StaffMember?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<StaffMember?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StaffMember>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(StaffMember staffMember, CancellationToken cancellationToken = default);

    Task UpdateAsync(StaffMember staffMember, CancellationToken cancellationToken = default);
}
