using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Communicate;
using SchoolsNet.Application.Events;
using SchoolsNet.Application.Mat;
using SchoolsNet.Application.Observe;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Events;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Observe;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Reporting;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Application.Tests.Engage;

public sealed class EngagementHandlerTests
{
    [Fact]
    public async Task Communicate_sends_email_to_year_audience_and_isolates_tenants()
    {
        var oak = SeedOak();
        var river = SeedRiver();
        var oakSend = await SendHandler(oak, User(RoleNames.SchoolBusinessManager)).HandleAsync(
            new SendCommunicationCommand(
                CommunicationChannels.Email,
                "Inset day",
                "School closed on Friday.",
                CommunicationAudienceTypes.Year,
                "Y3"));
        Assert.True(oakSend.Succeeded);
        Assert.Equal(CommunicationStatuses.Sent, oakSend.Value!.Status);
        Assert.Contains(oakSend.Value.Recipients, r => r.FamilyName == "Oakley");

        var riverList = await new ListCommunicationMessagesHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), river.Messages, river.Contacts)
            .HandleAsync(new ListCommunicationMessagesQuery());
        Assert.True(riverList.Succeeded);
        Assert.DoesNotContain(riverList.Value!, m => m.Recipients.Any(r => r.FamilyName == "Oakley"));
    }

    [Fact]
    public async Task Teacher_cannot_send_and_disabled_module_is_forbidden()
    {
        var oak = SeedOak();
        var teacher = await SendHandler(oak, User(RoleNames.Teacher)).HandleAsync(
            new SendCommunicationCommand(
                CommunicationChannels.Email, "Hello", "Body", CommunicationAudienceTypes.Year, "Y3"));
        Assert.Equal(AppErrorCodes.Forbidden, teacher.ErrorCode);

        var disabled = await new ListCommunicationAudiencesHandler(
            ResolvedTenant(), User(RoleNames.Slt), Disabled(ModuleRegistration.Communicate),
            oak.Pupils, oak.Groups, oak.Lists)
            .HandleAsync(new ListCommunicationAudiencesQuery());
        Assert.Equal(AppErrorCodes.Forbidden, disabled.ErrorCode);
    }

    [Fact]
    public async Task Custom_list_and_preview_use_mis_contacts()
    {
        var oak = SeedOak();
        var pupil = oak.Pupils.Items[0];
        var created = await new CreateCustomListHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), oak.Pupils, oak.Lists, Audit())
            .HandleAsync(new CreateCustomListCommand("Year 3 families", [pupil.Id]));
        Assert.True(created.Succeeded);

        var preview = await new PreviewAudienceHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(),
            oak.Pupils, oak.Groups, oak.Contacts, oak.Lists)
            .HandleAsync(new PreviewAudienceQuery(
                CommunicationAudienceTypes.Custom, created.Value!.Id.ToString(), CommunicationChannels.Email));
        Assert.True(preview.Succeeded);
        Assert.Contains(preview.Value!, r => r.FamilyName == "Oakley" && r.Address == "carol.oakley@example.com");
    }

    [Fact]
    public async Task Events_create_assign_consent_and_attendance()
    {
        var oak = SeedOak();
        var starts = DateTimeOffset.UtcNow.AddDays(7);
        var created = await new CreateSchoolEventHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Events, Audit())
            .HandleAsync(new CreateSchoolEventCommand(
                "Football club", SchoolEventTypes.Club, starts, starts.AddHours(1), "Field"));
        Assert.True(created.Succeeded);

        var pupil = oak.Pupils.Items[0];
        var assigned = await new AssignEventPupilsHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Events, oak.Pupils, Audit())
            .HandleAsync(new AssignEventPupilsCommand(created.Value!.Id, [pupil.Id]));
        Assert.True(assigned.Succeeded);

        var consent = await new RecordEventConsentHandler(
            ResolvedTenant(), User(RoleNames.Slt), EnabledModules(), oak.Events, oak.Pupils, Audit())
            .HandleAsync(new RecordEventConsentCommand(created.Value.Id, pupil.Id, EventConsentStatuses.Granted));
        Assert.True(consent.Succeeded);
        Assert.Equal(EventConsentStatuses.Granted, consent.Value!.Assignments[0].ConsentStatus);

        var attendance = await new RecordEventAttendanceHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Events, oak.Pupils, Audit())
            .HandleAsync(new RecordEventAttendanceCommand(created.Value.Id, pupil.Id, EventAttendanceStatuses.Present));
        Assert.True(attendance.Succeeded);
        Assert.Equal(1, attendance.Value!.PresentCount);
    }

    [Fact]
    public async Task Observe_records_lesson_against_open_priority_teacher_cannot()
    {
        var oak = SeedOak();
        var teacher = await new OpenImprovementPriorityHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Priorities, Audit())
            .HandleAsync(new OpenImprovementPriorityCommand("Writing", "Modelled writing.", "2026/2027"));
        Assert.Equal(AppErrorCodes.Forbidden, teacher.ErrorCode);

        var opened = await new OpenImprovementPriorityHandler(
            ResolvedTenant(), User(RoleNames.Slt), EnabledModules(), oak.Priorities, Audit())
            .HandleAsync(new OpenImprovementPriorityCommand("Writing", "Modelled writing.", "2026/2027"));
        Assert.True(opened.Succeeded);

        var staff = oak.Staff.Items[0];
        var recorded = await new RecordLessonObservationHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(),
            oak.Observations, oak.Priorities, oak.Staff, Audit())
            .HandleAsync(new RecordLessonObservationCommand(
                staff.Id, opened.Value!.Id, DateTimeOffset.UtcNow, "Writing", "Y3",
                ObservationJudgements.Good, "Clear modelled write."));
        Assert.True(recorded.Succeeded);
        Assert.Equal(staff.Name.FamilyName, recorded.Value!.TeacherFamilyName);
        Assert.Equal("Writing", recorded.Value.PriorityTitle);
    }

    [Fact]
    public async Task Mat_dashboard_aggregates_attendance_behaviour_and_assessment_counts()
    {
        var matId = Guid.CreateVersion7();
        var schools = new Mock<IMatSchoolSnapshotReader>();
        schools.Setup(s => s.ReadAsync(matId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new SchoolAggregateSnapshot(Guid.CreateVersion7(), "oak", "Oak Primary", 120, 0.96m, 2, 1, 18, 0),
                new SchoolAggregateSnapshot(Guid.CreateVersion7(), "river", "River High", 800, 0.93m, 12, 4, 40, 1)
            ]);
        var tracker = new Mock<IMatTrackerSnapshotReader>();
        tracker.Setup(t => t.ReadAsync(matId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new SchoolTrackerSnapshot(Guid.CreateVersion7(), "oak", "Oak Primary", 120, 5, 40),
                new SchoolTrackerSnapshot(Guid.CreateVersion7(), "river", "River High", 20, 3, 10)
            ]);

        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.MatId).Returns(matId);

        var dashboard = await new GetMatDashboardHandler(
            tenant.Object, User(RoleNames.MatLeader), EnabledModules(), schools.Object, tracker.Object)
            .HandleAsync(new GetMatDashboardQuery());
        Assert.True(dashboard.Succeeded);
        Assert.Equal(2, dashboard.Value!.SchoolCount);
        Assert.Equal(920, dashboard.Value.PupilCount);
        Assert.Equal(5, dashboard.Value.OpenBehaviourIncidents);
        Assert.Equal(8, dashboard.Value.GapPupilCount);

        var parent = await new GetMatDashboardHandler(
            tenant.Object, User(RoleNames.Parent), EnabledModules(), schools.Object, tracker.Object)
            .HandleAsync(new GetMatDashboardQuery());
        Assert.Equal(AppErrorCodes.Forbidden, parent.ErrorCode);
    }

    private static SendCommunicationHandler SendHandler(SchoolState school, ICurrentUser user) =>
        new(
            ResolvedTenant(),
            user,
            EnabledModules(),
            school.Pupils,
            school.Groups,
            school.Contacts,
            school.Lists,
            school.Messages,
            new SucceedingDispatcher(),
            Audit());

    private static SchoolState SeedOak()
    {
        var school = new SchoolState();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3", registrationGroup: "3A");
        var contact = Contact.Create(PersonName.Create("Carol", "Oakley"), email: "carol.oakley@example.com", phone: "01150001001");
        var staff = StaffMember.Create(PersonName.Create("Dave", "Oakstaff"), email: "dave@oak.schools.local");
        school.Pupils.Items.Add(pupil);
        school.Contacts.Items.Add(contact);
        school.Contacts.Links.Add(PupilContactLink.Create(pupil.Id, contact.Id, "Mother", 1, true));
        school.Staff.Items.Add(staff);
        var group = TeachingGroup.Create("Class 3A", "3A", GroupTypes.Registration, "Y3");
        school.Groups.Items.Add(group);
        school.Groups.Memberships.Add(group.AddMember(pupil.Id));
        return school;
    }

    private static SchoolState SeedRiver()
    {
        var school = new SchoolState();
        var pupil = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");
        var contact = Contact.Create(PersonName.Create("Eve", "Rivers"), email: "eve.rivers@example.com");
        school.Pupils.Items.Add(pupil);
        school.Contacts.Items.Add(contact);
        school.Contacts.Links.Add(PupilContactLink.Create(pupil.Id, contact.Id, "Father", 1, true));
        return school;
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        tenant.SetupGet(t => t.Slug).Returns("oak");
        tenant.SetupGet(t => t.MatId).Returns(Guid.CreateVersion7());
        return tenant.Object;
    }

    private static ICurrentUser User(string role)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Email).Returns("staff@oak.schools.local");
        user.SetupGet(u => u.Roles).Returns([role]);
        return user.Object;
    }

    private static IModuleRepository EnabledModules()
    {
        var modules = new Mock<IModuleRepository>();
        modules.Setup(m => m.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        return modules.Object;
    }

    private static IModuleRepository Disabled(string moduleId)
    {
        var modules = new Mock<IModuleRepository>();
        modules.Setup(m => m.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string id, CancellationToken _) => !string.Equals(id, moduleId, StringComparison.OrdinalIgnoreCase));
        return modules.Object;
    }

    private static IAuditWriter Audit()
    {
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return audit.Object;
    }

    private sealed class SchoolState
    {
        public PupilRepo Pupils { get; } = new();
        public ContactRepo Contacts { get; } = new();
        public GroupRepo Groups { get; } = new();
        public MessageRepo Messages { get; } = new();
        public ListRepo Lists { get; } = new();
        public EventRepo Events { get; } = new();
        public PriorityRepo Priorities { get; } = new();
        public ObservationRepo Observations { get; } = new();
        public StaffRepo Staff { get; } = new();
    }

    private sealed class SucceedingDispatcher : ICommunicationDispatcher
    {
        public Task<CommunicationDispatchResult> SendAsync(
            string channel, string address, string subject, string body, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CommunicationDispatchResult(true, null));
    }

    private sealed class PupilRepo : IPupilRepository
    {
        public List<Pupil> Items { get; } = [];
        public Task<Pupil?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Id == id));
        public Task<Pupil?> GetByUpnAsync(string upn, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Upn == upn));
        public Task<IReadOnlyList<Pupil>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Pupil>>(Items);
        public Task<IReadOnlyList<Pupil>> ListByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var set = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<Pupil>>(Items.Where(p => set.Contains(p.Id)).ToList());
        }
        public Task AddAsync(Pupil pupil, CancellationToken cancellationToken = default)
        {
            Items.Add(pupil);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(Pupil pupil, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>([]);
    }

    private sealed class ContactRepo : IContactRepository
    {
        public List<Contact> Items { get; } = [];
        public List<PupilContactLink> Links { get; } = [];
        public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Contact>>(Items);
        public Task<IReadOnlyList<Contact>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var set = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<Contact>>(Items.Where(c => set.Contains(c.Id)).ToList());
        }
        public Task<IReadOnlyList<PupilContactLink>> ListPupilLinksAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>(Links);
        public Task AddAsync(Contact contact, CancellationToken cancellationToken = default)
        {
            Items.Add(contact);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class GroupRepo : ITeachingGroupRepository
    {
        public List<TeachingGroup> Items { get; } = [];
        public List<GroupMembership> Memberships { get; } = [];
        public Task<TeachingGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(g => g.Id == id));
        public Task<IReadOnlyList<TeachingGroup>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TeachingGroup>>(Items);
        public Task AddAsync(TeachingGroup group, CancellationToken cancellationToken = default)
        {
            Items.Add(group);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(TeachingGroup group, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default)
        {
            Memberships.Add(membership);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(Guid teachingGroupId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>(Memberships.Where(m => m.TeachingGroupId == teachingGroupId).ToList());
        public Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>(Memberships.Where(m => m.PupilId == pupilId).ToList());
    }

    private sealed class MessageRepo : ICommunicationMessageRepository
    {
        public List<CommunicationMessage> Items { get; } = [];
        public Task<CommunicationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(m => m.Id == id));
        public Task<IReadOnlyList<CommunicationMessage>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CommunicationMessage>>(Items);
        public Task AddAsync(CommunicationMessage message, CancellationToken cancellationToken = default)
        {
            Items.Add(message);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(CommunicationMessage message, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ListRepo : ICustomRecipientListRepository
    {
        public List<CustomRecipientList> Items { get; } = [];
        public Task<CustomRecipientList?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(l => l.Id == id));
        public Task<IReadOnlyList<CustomRecipientList>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomRecipientList>>(Items);
        public Task AddAsync(CustomRecipientList list, CancellationToken cancellationToken = default)
        {
            Items.Add(list);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(CustomRecipientList list, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EventRepo : ISchoolEventRepository
    {
        public List<SchoolEvent> Items { get; } = [];
        public Task<SchoolEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(e => e.Id == id));
        public Task<IReadOnlyList<SchoolEvent>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SchoolEvent>>(Items);
        public Task AddAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken = default)
        {
            Items.Add(schoolEvent);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class PriorityRepo : IImprovementPriorityRepository
    {
        public List<ImprovementPriority> Items { get; } = [];
        public Task<ImprovementPriority?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Id == id));
        public Task<IReadOnlyList<ImprovementPriority>> ListAsync(string? academicYear, CancellationToken cancellationToken = default)
        {
            IEnumerable<ImprovementPriority> query = Items;
            if (!string.IsNullOrWhiteSpace(academicYear))
            {
                query = query.Where(p => p.AcademicYear == academicYear);
            }

            return Task.FromResult<IReadOnlyList<ImprovementPriority>>(query.ToList());
        }
        public Task AddAsync(ImprovementPriority priority, CancellationToken cancellationToken = default)
        {
            Items.Add(priority);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(ImprovementPriority priority, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ObservationRepo : ILessonObservationRepository
    {
        public List<LessonObservation> Items { get; } = [];
        public Task<LessonObservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(o => o.Id == id));
        public Task<IReadOnlyList<LessonObservation>> ListAsync(Guid? improvementPriorityId, CancellationToken cancellationToken = default)
        {
            IEnumerable<LessonObservation> query = Items;
            if (improvementPriorityId is not null)
            {
                query = query.Where(o => o.ImprovementPriorityId == improvementPriorityId);
            }

            return Task.FromResult<IReadOnlyList<LessonObservation>>(query.ToList());
        }
        public Task AddAsync(LessonObservation observation, CancellationToken cancellationToken = default)
        {
            Items.Add(observation);
            return Task.CompletedTask;
        }
    }

    private sealed class StaffRepo : IStaffRepository
    {
        public List<StaffMember> Items { get; } = [];
        public Task<StaffMember?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(s => s.Id == id));
        public Task<StaffMember?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(s => s.UserAccountId == userAccountId));
        public Task<IReadOnlyList<StaffMember>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StaffMember>>(Items);
        public Task AddAsync(StaffMember staffMember, CancellationToken cancellationToken = default)
        {
            Items.Add(staffMember);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(StaffMember staffMember, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
