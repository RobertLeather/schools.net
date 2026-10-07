using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Attendance;

public sealed class AttendanceRegister : AggregateRoot
{
    public Guid TeachingGroupId { get; private set; }
    public DateOnly SessionDate { get; private set; }
    public string Session { get; private set; } = null!;
    public string Status { get; private set; } = RegisterStatuses.Open;
    public Guid TakenByUserId { get; private set; }
    public DateTimeOffset? TakenAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<AttendanceMark> _marks = [];
    public IReadOnlyList<AttendanceMark> Marks => _marks;

    private AttendanceRegister()
    {
    }

    private AttendanceRegister(
        Guid id,
        Guid teachingGroupId,
        DateOnly sessionDate,
        string session,
        Guid takenByUserId) : base(id)
    {
        TeachingGroupId = teachingGroupId;
        SessionDate = sessionDate;
        Session = session;
        TakenByUserId = takenByUserId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static AttendanceRegister Open(
        Guid teachingGroupId,
        DateOnly sessionDate,
        string session,
        Guid takenByUserId)
    {
        if (teachingGroupId == Guid.Empty)
        {
            throw new ArgumentException("Teaching group id is required.", nameof(teachingGroupId));
        }

        if (takenByUserId == Guid.Empty)
        {
            throw new ArgumentException("Taken-by user id is required.", nameof(takenByUserId));
        }

        if (string.IsNullOrWhiteSpace(session) || !AttendanceSessions.IsValid(session))
        {
            throw new ArgumentException("Session must be AM or PM.", nameof(session));
        }

        var register = new AttendanceRegister(
            Guid.CreateVersion7(),
            teachingGroupId,
            sessionDate,
            AttendanceSessions.Normalise(session),
            takenByUserId);

        register.Raise(new AttendanceRegisterOpened(
            register.Id,
            teachingGroupId,
            sessionDate,
            register.Session));
        return register;
    }

    /// <summary>ATT-01: save marks for a same-day (or still-open) register.</summary>
    public void SaveMarks(
        IEnumerable<AttendanceMarkInput> inputs,
        IReadOnlySet<string> validCodes,
        Guid userId,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(validCodes);

        if (SessionDate < today)
        {
            throw new InvalidOperationException("Historical registers must be amended with authorisation.");
        }

        ApplyMarks(inputs, validCodes, userId, isAmend: false);
        Status = RegisterStatuses.Taken;
        TakenByUserId = userId;
        TakenAt = DateTimeOffset.UtcNow;
        Touch();
        Raise(new AttendanceRegisterTaken(Id, _marks.Count));
    }

    /// <summary>ATT-01: reopen a taken register on the same day.</summary>
    public void Reopen(DateOnly today)
    {
        if (SessionDate != today)
        {
            throw new InvalidOperationException("A register can only be reopened on the same day.");
        }

        Status = RegisterStatuses.Open;
        Touch();
    }

    /// <summary>ATT-02: authorised amend of a historical (or same-day) mark.</summary>
    public void AmendMark(
        Guid pupilId,
        string code,
        string? notes,
        Guid userId,
        bool isAuthorised,
        DateOnly today,
        IReadOnlySet<string> validCodes)
    {
        ArgumentNullException.ThrowIfNull(validCodes);

        if (SessionDate < today && !isAuthorised)
        {
            throw new InvalidOperationException("Historical registers can only be amended by authorised staff.");
        }

        EnsureValidCode(code, validCodes);
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        var existing = _marks.FirstOrDefault(m => m.PupilId == pupilId);
        var previous = existing?.Code;
        if (existing is null)
        {
            _marks.Add(AttendanceMark.Create(Id, pupilId, code, notes, userId));
        }
        else
        {
            existing.Amend(code, notes, userId);
        }

        Touch();
        Raise(new AttendanceMarkAmended(Id, pupilId, previous, code.Trim(), userId));
    }

    public void HydrateMarks(IEnumerable<AttendanceMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        _marks.Clear();
        _marks.AddRange(marks);
    }

    private void ApplyMarks(
        IEnumerable<AttendanceMarkInput> inputs,
        IReadOnlySet<string> validCodes,
        Guid userId,
        bool isAmend)
    {
        var seen = new HashSet<Guid>();
        foreach (var input in inputs)
        {
            if (input.PupilId == Guid.Empty)
            {
                throw new ArgumentException("Each mark must include a pupil id.");
            }

            if (!seen.Add(input.PupilId))
            {
                throw new InvalidOperationException("A pupil can only have one mark on a register.");
            }

            EnsureValidCode(input.Code, validCodes);
            var existing = _marks.FirstOrDefault(m => m.PupilId == input.PupilId);
            if (existing is null)
            {
                _marks.Add(AttendanceMark.Create(Id, input.PupilId, input.Code, input.Notes, userId));
            }
            else if (isAmend)
            {
                existing.Amend(input.Code, input.Notes, userId);
            }
            else
            {
                existing.Amend(input.Code, input.Notes, userId);
            }
        }
    }

    private static void EnsureValidCode(string code, IReadOnlySet<string> validCodes)
    {
        if (string.IsNullOrWhiteSpace(code) || !validCodes.Contains(code.Trim()))
        {
            throw new ArgumentException("Unknown attendance code.", nameof(code));
        }
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
