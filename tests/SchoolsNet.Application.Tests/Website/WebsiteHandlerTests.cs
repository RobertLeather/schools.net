using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Website;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Website;

namespace SchoolsNet.Application.Tests.Website;

public sealed class WebsiteHandlerTests
{
    [Fact]
    public async Task Each_school_gets_its_own_website_bound_to_that_tenant()
    {
        var oak = Harness.For("oak", "Oak Primary", SchoolPhase.Primary);
        var river = Harness.For("river", "River Secondary", SchoolPhase.Secondary);

        var oakSite = await oak.Get.HandleAsync();
        var riverSite = await river.Get.HandleAsync();

        Assert.True(oakSite.Succeeded);
        Assert.Equal("Oak Primary", oakSite.Value!.SchoolName);
        Assert.Contains(oakSite.Value.Compliance, item => item.Id == DfePublicationCatalogue.PeSportPremium);
        Assert.DoesNotContain(oakSite.Value.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.Careers);

        Assert.Equal("River Secondary", riverSite.Value!.SchoolName);
        Assert.Contains(riverSite.Value.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.Careers);
        Assert.DoesNotContain(riverSite.Value.Pages, page => page.Title == "Oak Primary");
    }

    [Fact]
    public async Task Stored_name_is_replaced_by_the_tenant_on_load()
    {
        var harness = Harness.For("oak", "Oak Primary", SchoolPhase.Primary, RoleNames.Headteacher);
        harness.Websites.Site = SchoolWebsite.Open("Someone Else", "999", SchoolPhase.Secondary);

        var loaded = await harness.Get.HandleAsync();

        Assert.True(loaded.Succeeded);
        Assert.Equal("Oak Primary", loaded.Value!.SchoolName);
        Assert.Equal(nameof(SchoolPhase.Primary), loaded.Value.Phase);
        Assert.Contains(loaded.Value.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.PeSportPremium);
    }

    [Fact]
    public async Task Teachers_can_view_but_only_editors_change_pages()
    {
        var teacher = Harness.For("oak", "Oak Primary", SchoolPhase.Primary, RoleNames.Teacher);
        var viewed = await teacher.Get.HandleAsync();
        Assert.True(viewed.Succeeded);
        Assert.False(viewed.Value!.CanEdit);
        Assert.Equal(Guid.Empty, viewed.Value.Id);
        Assert.Null(teacher.Websites.Site);

        var denied = await teacher.Add.HandleAsync(new AddWebsitePageCommand(
            Guid.CreateVersion7(), "News", WebsitePageKinds.Page, null, null, null));
        Assert.Equal(AppErrorCodes.Forbidden, denied.ErrorCode);

        var editor = Harness.For("oak", "Oak Primary", SchoolPhase.Primary, RoleNames.SchoolBusinessManager);
        await editor.Get.HandleAsync();
        var group = TeachingGroup.Create("Class 3A", "3A", GroupTypes.Registration, "Y3");
        editor.Groups.Items.Add(group);
        var added = await editor.Add.HandleAsync(new AddWebsitePageCommand(
            editor.Websites.Site!.Welcome.Id, "Trip consent", WebsitePageKinds.Notice, null, "Y3", group.Id));
        Assert.True(added.Succeeded);
        Assert.Contains(added.Value!.Pages, page => page.Kind == WebsitePageKinds.Notice && page.AudienceYearGroup == "Y3" && page.AudienceGroupId == group.Id);
    }

    [Fact]
    public async Task Public_site_hides_unpublished_pages_and_names_the_class()
    {
        var harness = Harness.For("oak", "Oak Primary", SchoolPhase.Primary);
        await harness.Get.HandleAsync();
        var site = harness.Websites.Site!;
        var group = TeachingGroup.Create("Class 3A", "3A", GroupTypes.Registration, "Y3");
        harness.Groups.Items.Add(group);
        var notice = site.AddPage(site.Welcome.Id, "Trip consent", WebsitePageKinds.Notice, null, "Y3", group.Id);
        site.SetPagePublished(notice.Id, true);
        site.SetPagePublished(site.Welcome.Id, true);
        site.UpdateContact("1 School Lane", "01632 960000", null, "Mrs Patel", null);

        var anonymous = Harness.CopyPublic(harness);
        var published = await anonymous.Public.HandleAsync();

        Assert.True(published.Succeeded);
        Assert.Equal("Oak Primary", published.Value!.SchoolName);
        Assert.Contains(published.Value.Pages, page => page.Slug == "welcome");
        Assert.Contains(published.Value.Notices, noticeDto => noticeDto.GroupName == "Class 3A" && noticeDto.YearGroup == "Y3");
        Assert.DoesNotContain(published.Value.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.Curriculum);
        Assert.Contains(published.Value.Statutory, item => item.Id == DfePublicationCatalogue.ContactDetails);
    }

    [Fact]
    public async Task Disabled_module_and_missing_sign_in_are_rejected()
    {
        var disabled = Harness.For("oak", "Oak Primary", SchoolPhase.Primary, moduleEnabled: false);
        var editor = await disabled.Get.HandleAsync();
        Assert.Equal(AppErrorCodes.Forbidden, editor.ErrorCode);

        var signedOut = Harness.For("oak", "Oak Primary", SchoolPhase.Primary, authenticated: false);
        var unauthorised = await signedOut.Get.HandleAsync();
        Assert.Equal(AppErrorCodes.Unauthorized, unauthorised.ErrorCode);

        var publicSite = await signedOut.Public.HandleAsync();
        Assert.True(publicSite.Succeeded);
        Assert.Equal("Oak Primary", publicSite.Value!.SchoolName);
    }

    private sealed class Harness
    {
        public WebsiteRepo Websites { get; }
        public GroupRepo Groups { get; }
        public GetSchoolWebsiteHandler Get { get; }
        public GetPublicSchoolWebsiteHandler Public { get; }
        public AddWebsitePageHandler Add { get; }

        private Harness(
            WebsiteRepo websites,
            GroupRepo groups,
            GetSchoolWebsiteHandler get,
            GetPublicSchoolWebsiteHandler publicSite,
            AddWebsitePageHandler add)
        {
            Websites = websites;
            Groups = groups;
            Get = get;
            Public = publicSite;
            Add = add;
        }

        public static Harness For(
            string slug,
            string name,
            SchoolPhase phase,
            string role = RoleNames.Headteacher,
            bool moduleEnabled = true,
            bool authenticated = true)
        {
            var tenant = Tenant.Provision(TenantSlug.Create(slug), name, phase, urn: slug == "oak" ? "100001" : "100002");
            tenant.Activate();
            var tenants = new Mock<ITenantRepository>();
            tenants.Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(tenant);

            var modules = new Mock<IModuleRepository>();
            modules.Setup(repo => repo.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string id, CancellationToken _) =>
                    moduleEnabled || !string.Equals(id, ModuleRegistration.SchoolWebsite, StringComparison.OrdinalIgnoreCase));

            var audit = new Mock<IAuditWriter>();
            audit.Setup(writer => writer.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            var currentTenant = new Mock<ICurrentTenant>();
            currentTenant.SetupGet(item => item.IsResolved).Returns(true);
            currentTenant.SetupGet(item => item.TenantId).Returns(tenant.Id);
            currentTenant.SetupGet(item => item.Slug).Returns(slug);
            currentTenant.SetupGet(item => item.DatabaseName).Returns($"school_{slug}");

            var user = new Mock<ICurrentUser>();
            user.SetupGet(item => item.IsAuthenticated).Returns(authenticated);
            user.SetupGet(item => item.UserId).Returns(authenticated ? Guid.CreateVersion7() : null);
            user.SetupGet(item => item.Email).Returns($"staff@{slug}.schools.local");
            user.SetupGet(item => item.Roles).Returns(authenticated ? [role] : []);

            var websites = new WebsiteRepo();
            var groups = new GroupRepo();
            var workspace = new WebsiteWorkspace(
                currentTenant.Object,
                user.Object,
                modules.Object,
                tenants.Object,
                websites,
                groups,
                audit.Object);
            return new Harness(
                websites,
                groups,
                new GetSchoolWebsiteHandler(workspace),
                new GetPublicSchoolWebsiteHandler(workspace),
                new AddWebsitePageHandler(workspace));
        }

        public static Harness CopyPublic(Harness source)
        {
            var copy = For("oak", "Oak Primary", SchoolPhase.Primary, authenticated: false);
            copy.Websites.Site = source.Websites.Site;
            copy.Groups.Items.AddRange(source.Groups.Items);
            return copy;
        }
    }

    private sealed class WebsiteRepo : ISchoolWebsiteRepository
    {
        public SchoolWebsite? Site { get; set; }

        public Task<SchoolWebsite?> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(Site);

        public Task AddAsync(SchoolWebsite website, CancellationToken cancellationToken = default)
        {
            Site = website;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(SchoolWebsite website, CancellationToken cancellationToken = default)
        {
            Site = website;
            return Task.CompletedTask;
        }
    }

    private sealed class GroupRepo : ITeachingGroupRepository
    {
        public List<TeachingGroup> Items { get; } = [];

        public Task<TeachingGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(group => group.Id == id));

        public Task<IReadOnlyList<TeachingGroup>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TeachingGroup>>(Items);

        public Task AddAsync(TeachingGroup group, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(TeachingGroup group, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(Guid teachingGroupId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>([]);

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>([]);
    }
}
