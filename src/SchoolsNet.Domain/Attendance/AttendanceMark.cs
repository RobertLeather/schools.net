using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Attendance;

public sealed class AttendanceMark : Entity
{
    public Guid RegisterId { get; private set; }
    public Guid PupilId { get; private set; }
    public string Code { get; private set; } = null!;
    public string? Notes { get; private set; }
    public DateTimeOffset MarkedAt { get; private set; }
    public Guid MarkedByUserId { get; private set; }
    public DateTimeOffset? LastAmendedAt { get; private set; }
    public Guid? LastAmendedByUserId { get; private set; }

    private AttendanceMark()
    {
    }

    private AttendanceMark(
        Guid id,
        Guid registerId,
        Guid pupilId,
        string code,
        string? notes,
        Guid markedByUserId) : base(id)
    {
        RegisterId = registerId;
        PupilId = pupilId;
        Code = code;
        Notes = notes;
        MarkedByUserId = markedByUserId;
        MarkedAt = DateTimeOffset.UtcNow;
    }

    public static AttendanceMark Create(
        Guid registerId,
        Guid pupilId,
        string code,
        string? notes,
        Guid markedByUserId)
    {
        if (registerId == Guid.Empty)
        {
            throw new ArgumentException("Register id is required.", nameof(registerId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        if (markedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Marked-by user id is required.", nameof(markedByUserId));
        }

        return new AttendanceMark(
            Guid.CreateVersion7(),
            registerId,
            pupilId,
            code.Trim(),
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            markedByUserId);
    }

    public void Amend(string code, string? notes, Guid amendedByUserId)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        if (amendedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Amended-by user id is required.", nameof(amendedByUserId));
        }

        Code = code.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        LastAmendedAt = DateTimeOffset.UtcNow;
        LastAmendedByUserId = amendedByUserId;
    }
}
