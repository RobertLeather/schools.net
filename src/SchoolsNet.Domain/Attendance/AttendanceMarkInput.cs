namespace SchoolsNet.Domain.Attendance;

public sealed record AttendanceMarkInput(Guid PupilId, string Code, string? Notes);
