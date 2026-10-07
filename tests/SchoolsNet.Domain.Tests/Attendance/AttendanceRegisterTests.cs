using SchoolsNet.Domain.Attendance;

namespace SchoolsNet.Domain.Tests.Attendance;

public sealed class AttendanceRegisterTests
{
    private static readonly HashSet<string> Codes = ["/", "I", "O", "N"];

    [Fact]
    public void Open_creates_am_register_and_raises_event()
    {
        var groupId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();
        var date = new DateOnly(2026, 10, 7);

        var register = AttendanceRegister.Open(groupId, date, "am", userId);

        Assert.Equal(groupId, register.TeachingGroupId);
        Assert.Equal(date, register.SessionDate);
        Assert.Equal("AM", register.Session);
        Assert.Equal(RegisterStatuses.Open, register.Status);
        Assert.Empty(register.Marks);
        Assert.Single(register.DomainEvents.OfType<AttendanceRegisterOpened>());
    }

    [Fact]
    public void Open_rejects_invalid_session()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            AttendanceRegister.Open(Guid.CreateVersion7(), new DateOnly(2026, 10, 7), "eve", Guid.CreateVersion7()));

        Assert.Equal("session", ex.ParamName);
    }

    [Fact]
    public void SaveMarks_takes_same_day_register()
    {
        var today = new DateOnly(2026, 10, 7);
        var register = AttendanceRegister.Open(Guid.CreateVersion7(), today, "AM", Guid.CreateVersion7());
        var pupilId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        register.SaveMarks([new AttendanceMarkInput(pupilId, "/", null)], Codes, userId, today);

        Assert.Equal(RegisterStatuses.Taken, register.Status);
        var mark = Assert.Single(register.Marks);
        Assert.Equal("/", mark.Code);
        Assert.Equal(pupilId, mark.PupilId);
        Assert.Single(register.DomainEvents.OfType<AttendanceRegisterTaken>());
    }

    [Fact]
    public void SaveMarks_rejects_historical_register()
    {
        var register = AttendanceRegister.Open(
            Guid.CreateVersion7(),
            new DateOnly(2026, 10, 1),
            "AM",
            Guid.CreateVersion7());

        var ex = Assert.Throws<InvalidOperationException>(() =>
            register.SaveMarks(
                [new AttendanceMarkInput(Guid.CreateVersion7(), "/", null)],
                Codes,
                Guid.CreateVersion7(),
                new DateOnly(2026, 10, 7)));

        Assert.Contains("Historical", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Reopen_allows_same_day_only()
    {
        var today = new DateOnly(2026, 10, 7);
        var userId = Guid.CreateVersion7();
        var register = AttendanceRegister.Open(Guid.CreateVersion7(), today, "PM", userId);
        register.SaveMarks([new AttendanceMarkInput(Guid.CreateVersion7(), "/", null)], Codes, userId, today);

        register.Reopen(today);
        Assert.Equal(RegisterStatuses.Open, register.Status);

        Assert.Throws<InvalidOperationException>(() => register.Reopen(today.AddDays(1)));
    }

    [Fact]
    public void AmendMark_requires_authorisation_when_historical()
    {
        var register = AttendanceRegister.Open(
            Guid.CreateVersion7(),
            new DateOnly(2026, 9, 1),
            "AM",
            Guid.CreateVersion7());
        var pupilId = Guid.CreateVersion7();
        register.HydrateMarks([AttendanceMark.Create(register.Id, pupilId, "/", null, Guid.CreateVersion7())]);

        Assert.Throws<InvalidOperationException>(() =>
            register.AmendMark(pupilId, "I", "illness", Guid.CreateVersion7(), isAuthorised: false, new DateOnly(2026, 10, 7), Codes));

        register.AmendMark(pupilId, "I", "illness", Guid.CreateVersion7(), isAuthorised: true, new DateOnly(2026, 10, 7), Codes);
        Assert.Equal("I", register.Marks.Single().Code);
        Assert.Single(register.DomainEvents.OfType<AttendanceMarkAmended>());
    }

    [Fact]
    public void SaveMarks_rejects_unknown_code_and_duplicate_pupils()
    {
        var today = new DateOnly(2026, 10, 7);
        var register = AttendanceRegister.Open(Guid.CreateVersion7(), today, "AM", Guid.CreateVersion7());
        var pupilId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        Assert.Throws<ArgumentException>(() =>
            register.SaveMarks([new AttendanceMarkInput(pupilId, "ZZ", null)], Codes, userId, today));

        var ex = Assert.Throws<InvalidOperationException>(() =>
            register.SaveMarks(
                [
                    new AttendanceMarkInput(pupilId, "/", null),
                    new AttendanceMarkInput(pupilId, "I", null)
                ],
                Codes,
                userId,
                today));
        Assert.Contains("one mark", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
