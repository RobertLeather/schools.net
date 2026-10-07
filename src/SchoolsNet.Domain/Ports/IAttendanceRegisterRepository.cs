using SchoolsNet.Domain.Attendance;

namespace SchoolsNet.Domain.Ports;

public interface IAttendanceRegisterRepository
{
    Task<AttendanceRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AttendanceRegister?> GetByGroupSessionAsync(
        Guid teachingGroupId,
        DateOnly sessionDate,
        string session,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceRegister>> ListAsync(
        DateOnly? from,
        DateOnly? to,
        Guid? teachingGroupId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceRegister>> ListForPupilsAsync(
        IReadOnlyCollection<Guid> pupilIds,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    Task AddAsync(AttendanceRegister register, CancellationToken cancellationToken = default);

    Task UpdateAsync(AttendanceRegister register, CancellationToken cancellationToken = default);
}
