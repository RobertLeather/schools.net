using SchoolsNet.Domain.Events;

namespace SchoolsNet.Domain.Tests.Events;

public sealed class SchoolEventTests
{
    [Fact]
    public void Club_assigns_pupils_and_tracks_consent_and_attendance()
    {
        var user = Guid.CreateVersion7();
        var starts = DateTimeOffset.UtcNow.AddDays(7);
        var schoolEvent = SchoolEvent.Create(
            "Football club",
            SchoolEventTypes.Club,
            starts,
            starts.AddHours(1),
            "Playing field",
            user);
        var pupilId = Guid.CreateVersion7();
        schoolEvent.AssignPupils([pupilId]);
        schoolEvent.RecordConsent(pupilId, EventConsentStatuses.Granted);
        schoolEvent.RecordAttendance(pupilId, EventAttendanceStatuses.Present);

        Assert.Equal(SchoolEventStatuses.Scheduled, schoolEvent.Status);
        Assert.Equal(EventConsentStatuses.Granted, schoolEvent.Assignments[0].ConsentStatus);
        Assert.Equal(EventAttendanceStatuses.Present, schoolEvent.Assignments[0].AttendanceStatus);
    }

    [Fact]
    public void Cancelled_event_cannot_assign_pupils()
    {
        var user = Guid.CreateVersion7();
        var starts = DateTimeOffset.UtcNow.AddDays(2);
        var schoolEvent = SchoolEvent.Create(
            "Museum trip",
            SchoolEventTypes.Trip,
            starts,
            starts.AddHours(6),
            "Town museum",
            user);
        schoolEvent.Cancel();
        Assert.Equal(SchoolEventStatuses.Cancelled, schoolEvent.Status);
        Assert.Throws<InvalidOperationException>(() => schoolEvent.AssignPupils([Guid.CreateVersion7()]));
    }

    [Fact]
    public void End_must_be_after_start()
    {
        var starts = DateTimeOffset.UtcNow;
        Assert.Throws<ArgumentException>(() => SchoolEvent.Create(
            "Parents’ evening",
            SchoolEventTypes.ParentsEvening,
            starts,
            starts,
            "Hall",
            Guid.CreateVersion7()));
    }
}
