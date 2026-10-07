using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class AttendanceCodeRepository : IAttendanceCodeRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public AttendanceCodeRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    public async Task<IReadOnlyList<AttendanceCode>> ListAsync(CancellationToken cancellationToken = default) =>
        await _accessor.DbContext.AttendanceCodes.OrderBy(c => c.Code).ToListAsync(cancellationToken);
}
