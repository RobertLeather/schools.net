using SchoolsNet.Domain.Attendance;

namespace SchoolsNet.Domain.Ports;

public interface IAttendanceCodeRepository
{
    Task<IReadOnlyList<AttendanceCode>> ListAsync(CancellationToken cancellationToken = default);
}
