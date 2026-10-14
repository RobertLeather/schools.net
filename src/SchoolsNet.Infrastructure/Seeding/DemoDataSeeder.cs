using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Events;
using SchoolsNet.Domain.Observe;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Exams;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;
using SchoolsNet.Domain.Safeguarding;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Tracker;
using SchoolsNet.Infrastructure.Options;
using SchoolsNet.Infrastructure.Persistence;

namespace SchoolsNet.Infrastructure.Seeding;

/// <summary>
/// Seeds platform catalog + two demo school databases when SchoolsNet:SeedDemoTenants is true.
/// </summary>
public sealed class DemoDataSeeder : IHostedService
{
    private const string DemoPassword = "ChangeMe!123";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SchoolsNetOptions _options;
    private readonly ILogger<DemoDataSeeder> _logger;

    public DemoDataSeeder(
        IServiceScopeFactory scopeFactory,
        IOptions<SchoolsNetOptions> options,
        ILogger<DemoDataSeeder> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.SeedDemoTenants)
        {
            _logger.LogInformation("Demo tenant seeding skipped (SeedDemoTenants=false).");
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var platformDb = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var tenants = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        var provisioner = scope.ServiceProvider.GetRequiredService<ISchoolDbProvisioner>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var schoolFactory = scope.ServiceProvider.GetRequiredService<ISchoolDbContextFactory>();

        _logger.LogInformation("Seeding demo tenants into platform catalog {Database}.", platformDb.Database.GetDbConnection().Database);

        await EnsureDemoTenantAsync(
            tenants,
            provisioner,
            schoolFactory,
            hasher,
            platformDb,
            slug: "oak",
            name: "Oak Primary",
            phase: SchoolPhase.Primary,
            cancellationToken);

        await EnsureDemoTenantAsync(
            tenants,
            provisioner,
            schoolFactory,
            hasher,
            platformDb,
            slug: "river",
            name: "River Secondary",
            phase: SchoolPhase.Secondary,
            cancellationToken);

        await EnsureDemoMatAsync(platformDb, tenants, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureDemoTenantAsync(
        ITenantRepository tenants,
        ISchoolDbProvisioner provisioner,
        ISchoolDbContextFactory schoolFactory,
        IPasswordHasher hasher,
        PlatformDbContext platformDb,
        string slug,
        string name,
        SchoolPhase phase,
        CancellationToken cancellationToken)
    {
        var existing = await tenants.GetBySlugAsync(TenantSlug.Create(slug), cancellationToken);
        Tenant tenant;
        if (existing is null)
        {
            tenant = Tenant.Provision(
                TenantSlug.Create(slug),
                name,
                phase,
                defaultLanguage: "en");
            tenant.Activate();
            await tenants.AddAsync(tenant, cancellationToken);
            _logger.LogInformation("Provisioned catalog tenant {Slug} → {DatabaseName}.", slug, tenant.DatabaseName);
        }
        else
        {
            tenant = existing;
            _logger.LogInformation("Catalog tenant {Slug} already exists.", slug);
        }

        if (string.IsNullOrWhiteSpace(tenant.Urn) || string.IsNullOrWhiteSpace(tenant.LaEstab))
        {
            if (slug == "oak")
            {
                tenant.SetStatutoryIdentifiers("100001", "999/2001");
            }
            else
            {
                tenant.SetStatutoryIdentifiers("100002", "999/4001");
            }

            await tenants.UpdateAsync(tenant, cancellationToken);
        }

        if (tenant.CountryId is null)
        {
            var england = await platformDb.Countries.FirstAsync(
                country => country.Name == "England",
                cancellationToken);
            tenant.SetCountry(england.Id);
            await tenants.UpdateAsync(tenant, cancellationToken);
        }

        await provisioner.CreateDatabaseAsync(tenant.DatabaseName, cancellationToken);
        await provisioner.MigrateSchoolSchemaAsync(tenant.DatabaseName, cancellationToken);
        await SeedSchoolDataAsync(schoolFactory, hasher, tenant, platformDb, cancellationToken);
    }

    private async Task SeedSchoolDataAsync(
        ISchoolDbContextFactory schoolFactory,
        IPasswordHasher hasher,
        Tenant tenant,
        PlatformDbContext platformDb,
        CancellationToken cancellationToken)
    {
        await using var db = schoolFactory.Create(tenant.DatabaseName);
        var years = tenant.CountryId is Guid countryId
            ? await platformDb.SchoolYears
                .Where(year => year.CountryId == countryId)
                .OrderBy(year => year.Sequence)
                .ToListAsync(cancellationToken)
            : [];

        if (!await db.Roles.AnyAsync(cancellationToken))
        {
            db.Roles.AddRange(SchoolRole.SeedBuiltIn());
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded roles for {Slug}.", tenant.Slug.Value);
        }

        await EnsureModulesAsync(db, tenant, cancellationToken);

        var adminEmail = $"admin@{tenant.Slug.Value}.schools.local";
        var admin = await db.Users.FirstOrDefaultAsync(u => u.Email == adminEmail, cancellationToken);
        if (admin is null)
        {
            admin = UserAccount.CreateLocal(
                adminEmail,
                $"{tenant.Name} Admin",
                hasher.Hash(DemoPassword),
                preferredLanguage: "en");
            db.Users.Add(admin);
            await db.SaveChangesAsync(cancellationToken);

            var headteacher = await db.Roles.FirstAsync(r => r.Name == RoleNames.Headteacher, cancellationToken);
            db.UserRoles.Add(UserRoleAssignment.Create(admin.Id, headteacher.Id));
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded admin user {Email} for {Slug}.", adminEmail, tenant.Slug.Value);
        }

        if (!await db.Pupils.AnyAsync(cancellationToken))
        {
            SeedPeople(db, tenant.Slug.Value, admin.Id, years);
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded sample people for {Slug}.", tenant.Slug.Value);
        }

        await BackfillPupilYearsAsync(db, years, cancellationToken);

        await SeedPhase1Async(db, tenant, admin.Id, years, cancellationToken);
        await SeedPhase2Async(db, tenant, admin.Id, cancellationToken);
        await SeedPhase4Async(db, hasher, tenant, admin.Id, years, cancellationToken);
        await SeedPhase5Async(db, tenant, admin.Id, years, cancellationToken);
        await SeedPhase6Async(db, tenant, admin.Id, years, cancellationToken);
        await EnsureMatLeaderAsync(db, hasher, tenant, cancellationToken);
        await SeedSandboxIdpAsync(db, cancellationToken);
    }

    private async Task EnsureDemoMatAsync(
        PlatformDbContext platformDb,
        ITenantRepository tenants,
        CancellationToken cancellationToken)
    {
        var mat = await platformDb.Mats.FirstOrDefaultAsync(m => m.Slug == "riverside", cancellationToken);
        if (mat is null)
        {
            mat = Mat.Create("Riverside Trust", "riverside");
            platformDb.Mats.Add(mat);
            await platformDb.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded demo MAT {Slug}.", mat.Slug);
        }

        foreach (var slug in new[] { "oak", "river" })
        {
            var tenant = await tenants.GetBySlugAsync(TenantSlug.Create(slug), cancellationToken);
            if (tenant is null || tenant.MatId == mat.Id)
            {
                continue;
            }

            tenant.AssignToMat(mat.Id);
            await tenants.UpdateAsync(tenant, cancellationToken);
            _logger.LogInformation("Linked tenant {Slug} to MAT {Mat}.", slug, mat.Slug);
        }
    }

    private async Task EnsureMatLeaderAsync(
        SchoolDbContext db,
        IPasswordHasher hasher,
        Tenant tenant,
        CancellationToken cancellationToken)
    {
        if (tenant.Slug.Value != "oak")
        {
            return;
        }

        var email = "mat@oak.schools.local";
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return;
        }

        var user = UserAccount.CreateLocal(email, "Oak MAT Leader", hasher.Hash(DemoPassword), preferredLanguage: "en");
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        var role = await db.Roles.FirstAsync(r => r.Name == RoleNames.MatLeader, cancellationToken);
        db.UserRoles.Add(UserRoleAssignment.Create(user.Id, role.Id));
        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded MAT leader {Email} for {Slug}.", email, tenant.Slug.Value);
    }

    private async Task EnsureModulesAsync(SchoolDbContext db, Tenant tenant, CancellationToken cancellationToken)
    {
        var existing = await db.Modules.Select(m => m.ModuleId).ToListAsync(cancellationToken);
        var missing = ModuleRegistration.SeedBuiltIn(tenant.Phase)
            .Where(m => !existing.Contains(m.ModuleId, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        db.Modules.AddRange(missing);
        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Seeded modules for {Slug}: {Modules}.",
            tenant.Slug.Value,
            string.Join(", ", missing.Select(m => m.ModuleId)));
    }

    private async Task SeedPhase1Async(
        SchoolDbContext db,
        Tenant tenant,
        Guid adminUserId,
        IReadOnlyList<SchoolYear> years,
        CancellationToken cancellationToken)
    {
        if (!await db.AttendanceCodes.AnyAsync(cancellationToken))
        {
            db.AttendanceCodes.AddRange(AttendanceCode.SeedStatutory());
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded attendance codes for {Slug}.", tenant.Slug.Value);
        }

        var extraPupils = SeedExtraPupils(db, tenant.Slug.Value, years);
        if (extraPupils.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        if (await db.TeachingGroups.AnyAsync(cancellationToken))
        {
            return;
        }

        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        if (pupils.Count == 0)
        {
            return;
        }

        var (groupCode, yearGroup, groupName) = tenant.Slug.Value == "oak"
            ? ("3A", "Y3", "Class 3A")
            : ("10B", "Y10", "Class 10B");
        ApplyYearNames(pupils, years);

        var group = TeachingGroup.Create(groupName, groupCode, GroupTypes.Registration, yearGroup);
        db.TeachingGroups.Add(group);
        foreach (var pupil in pupils.Where(p =>
                     p.RegistrationGroup == groupCode
                     || MatchesYear(p, years, tenant.Slug.Value == "oak" ? "Year 3" : "Year 10")))
        {
            db.GroupMemberships.Add(group.AddMember(pupil.Id));
        }

        await db.SaveChangesAsync(cancellationToken);

        var members = await db.GroupMemberships
            .Where(m => m.TeachingGroupId == group.Id)
            .Select(m => m.PupilId)
            .ToListAsync(cancellationToken);
        var memberPupils = pupils.Where(p => members.Contains(p.Id)).ToList();
        SeedHistoricalRegisters(db, group, memberPupils, adminUserId, tenant.Slug.Value);

        var focus = memberPupils.FirstOrDefault();
        if (focus is not null)
        {
            db.SendPlans.Add(SendPlan.Create(
                focus.Id,
                tenant.Slug.Value == "oak" ? SendPlanTypes.SenSupport : SendPlanTypes.Ehcp,
                tenant.Slug.Value == "oak"
                    ? "Literacy support plan for class interventions."
                    : "EHCP outcomes reviewed with SENCO.",
                reviewDate: DateOnly.FromDateTime(DateTime.UtcNow.Date).AddMonths(3)));

            var incident = BehaviourIncident.Log(
                DateTimeOffset.UtcNow.AddDays(-3),
                tenant.Slug.Value == "oak" ? "Playground" : "Science lab",
                "disruption",
                tenant.Slug.Value == "oak"
                    ? "Raised voice during lining up; reminder given."
                    : "Talking over the teacher during practical.",
                adminUserId,
                [(focus.Id, InvolvementRoles.Subject)]);
            incident.RecordOutcome("Restorative conversation", adminUserId, sanction: "Break detention");
            db.BehaviourIncidents.Add(incident);
            foreach (var involvement in incident.Involvements)
            {
                db.BehaviourInvolvements.Add(involvement);
            }

            foreach (var outcome in incident.Outcomes)
            {
                db.BehaviourOutcomes.Add(outcome);
            }

            var concern = SafeguardingConcern.Record(
                focus.Id,
                DateTimeOffset.UtcNow.AddDays(-10),
                "attendance_welfare",
                tenant.Slug.Value == "oak"
                    ? "DSL-only: follow up unexplained absences with carer."
                    : "DSL-only: monitor late arrivals after exclusion period.",
                adminUserId,
                incident.Id);
            db.SafeguardingConcerns.Add(concern);
            incident.LinkSafeguardingConcern(concern.Id);
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded Phase 1 attendance and behaviour demo data for {Slug}.", tenant.Slug.Value);
    }

    private static List<Pupil> SeedExtraPupils(SchoolDbContext db, string slug, IReadOnlyList<SchoolYear> years)
    {
        var added = new List<Pupil>();
        if (slug == "oak")
        {
            if (!db.Pupils.Any(p => p.Upn == "A123456789013"))
            {
                var year = RequireYear(years, "Year 3");
                var nina = Pupil.Create(
                    PersonName.Create("Nina", "Oaklow"),
                    dateOfBirth: new DateOnly(2016, 7, 2),
                    upn: "A123456789013",
                    yearId: year.Id,
                    registrationGroup: "3A",
                    yearGroup: year.Name);
                db.Pupils.Add(nina);
                added.Add(nina);
            }

            if (!db.Pupils.Any(p => p.Upn == "A123456789014"))
            {
                var year = RequireYear(years, "Year 3");
                var tom = Pupil.Create(
                    PersonName.Create("Tom", "Oaks"),
                    dateOfBirth: new DateOnly(2016, 11, 19),
                    upn: "A123456789014",
                    yearId: year.Id,
                    registrationGroup: "3A",
                    yearGroup: year.Name);
                db.Pupils.Add(tom);
                added.Add(tom);
            }

            return added;
        }

        if (!db.Pupils.Any(p => p.Upn == "B987654321099"))
        {
            var year = RequireYear(years, "Year 10");
            var maya = Pupil.Create(
                PersonName.Create("Maya", "Riverton"),
                dateOfBirth: new DateOnly(2011, 2, 21),
                upn: "B987654321099",
                yearId: year.Id,
                registrationGroup: "10B",
                yearGroup: year.Name);
            db.Pupils.Add(maya);
            added.Add(maya);
        }

        return added;
    }

    private static void SeedHistoricalRegisters(
        SchoolDbContext db,
        TeachingGroup group,
        IReadOnlyList<Pupil> pupils,
        Guid adminUserId,
        string slug)
    {
        if (pupils.Count == 0)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        for (var daysAgo = 14; daysAgo >= 1; daysAgo--)
        {
            var date = today.AddDays(-daysAgo);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            var register = AttendanceRegister.Open(group.Id, date, AttendanceSessions.AM, adminUserId);
            var inputs = pupils.Select((pupil, index) =>
            {
                var code = ChooseSeedCode(slug, pupil.Name.FamilyName, daysAgo, index);
                return new AttendanceMarkInput(pupil.Id, code, Notes: null);
            }).ToList();
            register.SaveMarks(inputs, SeedCodeSet, adminUserId, date);
            db.AttendanceRegisters.Add(register);
            foreach (var mark in register.Marks)
            {
                db.AttendanceMarks.Add(mark);
            }
        }
    }

    private static readonly HashSet<string> SeedCodeSet = ["/", "I", "O", "N", "L"];

    private static string ChooseSeedCode(string slug, string familyName, int daysAgo, int index)
    {
        if (slug == "oak" && familyName.Equals("Oaklow", StringComparison.OrdinalIgnoreCase))
        {
            return daysAgo % 2 == 0 ? "O" : "I";
        }

        if (daysAgo % 7 == index)
        {
            return "L";
        }

        return "/";
    }

    private async Task SeedPhase2Async(
        SchoolDbContext db,
        Tenant tenant,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        if (await db.MealEligibilities.AnyAsync(cancellationToken))
        {
            return;
        }

        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        if (pupils.Count == 0)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        foreach (var (pupil, index) in pupils.Select((p, i) => (p, i)))
        {
            var (status, choice) = index switch
            {
                0 => (MealEligibilityStatuses.Fsm, MealChoices.Hot),
                1 => (MealEligibilityStatuses.UniversalInfant, MealChoices.Packed),
                _ => (MealEligibilityStatuses.Paid, MealChoices.Hot)
            };
            db.MealEligibilities.Add(PupilMealEligibility.Record(
                pupil.Id,
                status,
                choice,
                adminUserId,
                today.AddMonths(-6)));
        }

        await db.SaveChangesAsync(cancellationToken);
        var eligibility = await db.MealEligibilities.ToListAsync(cancellationToken);
        var defaults = eligibility.ToDictionary(e => e.PupilId, e => e.DefaultChoice);

        var seededDays = 0;
        for (var daysAgo = 5; daysAgo >= 1 && seededDays < 3; daysAgo--)
        {
            var date = today.AddDays(-daysAgo);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            var register = MealRegister.Open(date, adminUserId);
            var inputs = pupils.Select(p => new MealChoiceInput(p.Id, defaults.GetValueOrDefault(p.Id, MealChoices.Hot), null)).ToList();
            register.SaveChoices(inputs, defaults, adminUserId);
            db.MealRegisters.Add(register);
            foreach (var choice in register.Choices)
            {
                db.MealChoices.Add(choice);
            }

            seededDays++;
        }

        var phonicsPupils = pupils.Take(2).ToList();
        if (phonicsPupils.Count > 0)
        {
            db.StatutoryAssessments.Add(StatutoryAssessmentResult.Record(
                phonicsPupils[0].Id,
                StatutoryAssessmentTypes.Phonics,
                "phonics",
                "2026/2027",
                "Wa",
                new DateOnly(2026, 6, 15),
                adminUserId));
        }

        if (phonicsPupils.Count > 1)
        {
            db.StatutoryAssessments.Add(StatutoryAssessmentResult.Record(
                phonicsPupils[1].Id,
                StatutoryAssessmentTypes.Phonics,
                "phonics",
                "2026/2027",
                "Wt",
                new DateOnly(2026, 6, 15),
                adminUserId));
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded Phase 2 meals and statutory demo data for {Slug}.", tenant.Slug.Value);
    }

    private async Task SeedPhase4Async(
        SchoolDbContext db,
        IPasswordHasher hasher,
        Tenant tenant,
        Guid adminUserId,
        IReadOnlyList<SchoolYear> years,
        CancellationToken cancellationToken)
    {
        await EnsureRoleUserAsync(
            db,
            hasher,
            tenant,
            $"teacher@{tenant.Slug.Value}.schools.local",
            $"{tenant.Name} Teacher",
            RoleNames.Teacher,
            cancellationToken);
        await EnsureRoleUserAsync(
            db,
            hasher,
            tenant,
            $"sbm@{tenant.Slug.Value}.schools.local",
            $"{tenant.Name} Business Manager",
            RoleNames.SchoolBusinessManager,
            cancellationToken);

        if (await db.TrackerJudgements.AnyAsync(cancellationToken))
        {
            return;
        }

        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        ApplyYearNames(pupils, years);
        var primary = pupils.Where(p => TrackerFramework.IsPrimaryYearGroup(p.YearGroup)).ToList();
        if (primary.Count == 0)
        {
            return;
        }

        var statutory = await db.StatutoryAssessments.ToListAsync(cancellationToken);
        var plan = TrackerIngestor.Plan(statutory, [], adminUserId);
        foreach (var created in TrackerIngestor.ApplyInserts(plan))
        {
            db.TrackerJudgements.Add(created);
        }

        var year = TrackerCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow);
        var term = TrackerCalendar.CurrentTerm(DateTimeOffset.UtcNow);
        var focus = primary[0];
        db.TrackerJudgements.Add(TrackerJudgement.Record(
            focus.Id,
            TrackerSubjects.Reading,
            year,
            term,
            TrackerOutcomes.Expected,
            TrackerSources.Formative,
            adminUserId));
        db.TrackerJudgements.Add(TrackerJudgement.Record(
            focus.Id,
            TrackerSubjects.Writing,
            year,
            term,
            TrackerOutcomes.WorkingTowards,
            TrackerSources.Formative,
            adminUserId));
        db.TrackerJudgements.Add(TrackerJudgement.Record(
            focus.Id,
            TrackerSubjects.Maths,
            year,
            term,
            TrackerOutcomes.Expected,
            TrackerSources.Formative,
            adminUserId));

        if (primary.Count > 1)
        {
            var second = primary[1];
            db.TrackerJudgements.Add(TrackerJudgement.Record(
                second.Id,
                TrackerSubjects.Maths,
                year,
                term,
                TrackerOutcomes.Below,
                TrackerSources.Formative,
                adminUserId));
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded Phase 4 PASS Tracker demo data for {Slug}.", tenant.Slug.Value);
    }

    private async Task EnsureRoleUserAsync(
        SchoolDbContext db,
        IPasswordHasher hasher,
        Tenant tenant,
        string email,
        string displayName,
        string roleName,
        CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return;
        }

        var user = UserAccount.CreateLocal(email, displayName, hasher.Hash(DemoPassword), preferredLanguage: "en");
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        var role = await db.Roles.FirstAsync(r => r.Name == roleName, cancellationToken);
        db.UserRoles.Add(UserRoleAssignment.Create(user.Id, role.Id));
        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Role} user {Email} for {Slug}.", roleName, email, tenant.Slug.Value);
    }

    private async Task SeedSandboxIdpAsync(SchoolDbContext db, CancellationToken cancellationToken)
    {
        var sandbox = _options.SandboxOidc;
        if (string.IsNullOrWhiteSpace(sandbox.Authority))
        {
            return;
        }

        var authority = sandbox.Authority.Trim().TrimEnd('/');
        var existing = await db.IdpConfigs
            .Where(c => c.ProviderType == IdpProviderType.Oidc)
            .ToListAsync(cancellationToken);
        var match = existing.FirstOrDefault(c =>
            string.Equals(c.Authority, authority, StringComparison.OrdinalIgnoreCase)
            && string.Equals(c.ClientId, sandbox.ClientId, StringComparison.Ordinal));

        if (match is null)
        {
            if (existing.Count > 0)
            {
                return;
            }

            db.IdpConfigs.Add(
                IdpConfig.Create(
                    IdpProviderType.Oidc,
                    sandbox.Name,
                    sandbox.Authority,
                    sandbox.ClientId,
                    isEnabled: true,
                    backchannelAuthority: sandbox.BackchannelAuthority));
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded sandbox OIDC IdP {Authority}.", sandbox.Authority);
            return;
        }

        var desiredBackchannel = string.IsNullOrWhiteSpace(sandbox.BackchannelAuthority)
            ? null
            : sandbox.BackchannelAuthority.Trim().TrimEnd('/');
        if (string.Equals(match.BackchannelAuthority, desiredBackchannel, StringComparison.Ordinal))
        {
            return;
        }

        match.SetBackchannelAuthority(desiredBackchannel);
        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Updated sandbox OIDC back-channel for {Authority} to {Backchannel}.",
            sandbox.Authority,
            desiredBackchannel);
    }

    private static void SeedPeople(SchoolDbContext db, string slug, Guid adminUserId, IReadOnlyList<SchoolYear> years)
    {
        // Distinct rows per tenant so isolation tests can prove database separation.
        if (slug == "oak")
        {
            var year = RequireYear(years, "Year 3");
            var pupil = Pupil.Create(
                PersonName.Create("Alice", "Oakley", "Ali"),
                dateOfBirth: new DateOnly(2016, 3, 12),
                upn: "A123456789012",
                yearId: year.Id,
                registrationGroup: "3A",
                yearGroup: year.Name);
            pupil.SetProtectedInformation("SEN support", "DSL-only note for Oak.");
            var contact = Contact.Create(
                PersonName.Create("Carol", "Oakley"),
                email: "carol.oakley@example.com",
                phone: "0115 000 1001");
            var staff = StaffMember.Create(
                PersonName.Create("Dave", "Oakstaff"),
                email: "dave.oakstaff@oak.schools.local",
                staffCode: "OAK-DS",
                startDate: new DateOnly(2020, 9, 1));
            staff.LinkUserAccount(adminUserId);

            db.Pupils.Add(pupil);
            db.Contacts.Add(contact);
            db.Staff.Add(staff);
            db.PupilContactLinks.Add(
                PupilContactLink.Create(pupil.Id, contact.Id, "Mother", priority: 1, hasParentalResponsibility: true));
            return;
        }

        var riverYear = RequireYear(years, "Year 10");
        var riverPupil = Pupil.Create(
            PersonName.Create("Bob", "Rivers", "Bobby"),
            dateOfBirth: new DateOnly(2011, 8, 4),
            upn: "B987654321098",
            yearId: riverYear.Id,
            registrationGroup: "10B",
            yearGroup: riverYear.Name);
        var riverContact = Contact.Create(
            PersonName.Create("Eve", "Rivers"),
            email: "eve.rivers@example.com",
            phone: "0115 000 2002");
        var riverStaff = StaffMember.Create(
            PersonName.Create("Frank", "Riverstaff"),
            email: "frank.riverstaff@river.schools.local",
            staffCode: "RIV-FR",
            startDate: new DateOnly(2018, 1, 15));
        riverStaff.LinkUserAccount(adminUserId);

        db.Pupils.Add(riverPupil);
        db.Contacts.Add(riverContact);
        db.Staff.Add(riverStaff);
        db.PupilContactLinks.Add(
            PupilContactLink.Create(
                riverPupil.Id,
                riverContact.Id,
                "Father",
                priority: 1,
                hasParentalResponsibility: true));
    }

    private async Task SeedPhase5Async(
        SchoolDbContext db,
        Tenant tenant,
        Guid adminUserId,
        IReadOnlyList<SchoolYear> years,
        CancellationToken cancellationToken)
    {
        if (tenant.Phase is not (SchoolPhase.Secondary or SchoolPhase.AllThrough))
        {
            return;
        }

        if (!await db.Pupils.AnyAsync(p => p.Upn == "B987654321100", cancellationToken))
        {
            var year7 = RequireYear(years, "Year 7");
            db.Pupils.Add(Pupil.Create(
                PersonName.Create("Sam", "Brook"),
                dateOfBirth: new DateOnly(2014, 5, 3),
                upn: "B987654321100",
                yearId: year7.Id,
                registrationGroup: "7A",
                yearGroup: year7.Name));
        }

        if (!await db.Pupils.AnyAsync(p => p.Upn == "B987654321101", cancellationToken))
        {
            var year12 = RequireYear(years, "Year 12");
            db.Pupils.Add(Pupil.Create(
                PersonName.Create("Aisha", "Khan"),
                dateOfBirth: new DateOnly(2009, 1, 18),
                upn: "B987654321101",
                yearId: year12.Id,
                registrationGroup: "12A",
                yearGroup: year12.Name));
        }

        await db.SaveChangesAsync(cancellationToken);

        if (await db.ProgressRecords.AnyAsync(cancellationToken))
        {
            return;
        }

        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        ApplyYearNames(pupils, years);
        var year = ProgressCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow);
        var checkpoint = ProgressCalendar.CurrentCheckpoint(DateTimeOffset.UtcNow);
        var seriesYear = int.Parse(year.Split('/')[1], System.Globalization.CultureInfo.InvariantCulture);
        var series = $"{seriesYear}-06";

        void AddProgress(Pupil pupil, string subject, string current, string target, string effort)
        {
            var keyStage = SecondaryFramework.KeyStageForYearGroup(pupil.YearGroup)!;
            db.ProgressRecords.Add(ProgressRecord.Record(
                pupil.Id,
                subject,
                year,
                checkpoint,
                keyStage,
                pupil.YearGroup!,
                current,
                target,
                effort,
                adminUserId));
        }

        var bob = pupils.FirstOrDefault(p => p.Upn == "B987654321098");
        var maya = pupils.FirstOrDefault(p => p.Upn == "B987654321099");
        var sam = pupils.FirstOrDefault(p => p.Upn == "B987654321100");
        var aisha = pupils.FirstOrDefault(p => p.Upn == "B987654321101");
        if (bob is null || maya is null || sam is null || aisha is null)
        {
            _logger.LogWarning("Skipped Phase 5 demo grades for {Slug}; sample pupils were missing.", tenant.Slug.Value);
            return;
        }

        AddProgress(bob, ProgressSubjects.English, "4", "6", ProgressEfforts.RequiresImprovement);
        AddProgress(bob, ProgressSubjects.Maths, "7", "6", ProgressEfforts.Good);
        AddProgress(bob, ProgressSubjects.Science, "5", "5", ProgressEfforts.Good);
        AddProgress(maya, ProgressSubjects.English, "5", "5", ProgressEfforts.Good);
        AddProgress(maya, ProgressSubjects.Maths, "6", "6", ProgressEfforts.Excellent);
        AddProgress(maya, ProgressSubjects.Science, "3", "5", ProgressEfforts.RequiresImprovement);
        AddProgress(sam, ProgressSubjects.English, "3", "3", ProgressEfforts.Good);
        AddProgress(sam, ProgressSubjects.Maths, "3", "4", ProgressEfforts.Good);
        AddProgress(sam, ProgressSubjects.Science, "4", "4", ProgressEfforts.Excellent);
        AddProgress(aisha, ProgressSubjects.English, "a", "b", ProgressEfforts.Excellent);
        AddProgress(aisha, ProgressSubjects.Maths, "b", "b", ProgressEfforts.Good);
        AddProgress(aisha, ProgressSubjects.Science, "c", "b", ProgressEfforts.RequiresImprovement);

        db.AnalyticsInterventions.Add(AnalyticsIntervention.Open(
            bob.Id,
            ProgressSubjects.English,
            year,
            SecondaryKeyStages.KeyStage4,
            "English is two grades below target.",
            "Weekly small-group English intervention.",
            adminUserId));

        db.SefEvidenceNotes.Add(SefEvidence.Record(
            year,
            SecondaryKeyStages.KeyStage4,
            SefAspects.Progress,
            SefJudgements.Strength,
            "KS4 maths pupils are on or above their in-year target.",
            adminUserId));

        db.ExamEntries.Add(ExamEntry.Enter(
            bob.Id, ExamQualifications.Gcse, ProgressSubjects.Maths, series, "1MA1", SecondaryKeyStages.KeyStage4, adminUserId));
        var mayaEnglish = ExamEntry.Enter(
            maya.Id, ExamQualifications.Gcse, ProgressSubjects.English, series, "1EN0", SecondaryKeyStages.KeyStage4, adminUserId);
        mayaEnglish.RecordResult("5", adminUserId);
        db.ExamEntries.Add(mayaEnglish);
        db.ExamEntries.Add(ExamEntry.Enter(
            aisha.Id, ExamQualifications.ALevel, ProgressSubjects.Maths, series, "9MA0", SecondaryKeyStages.KeyStage5, adminUserId));

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded Phase 5 progress, analytics, and exams for {Slug}.", tenant.Slug.Value);
    }

    private async Task SeedPhase6Async(
        SchoolDbContext db,
        Tenant tenant,
        Guid adminUserId,
        IReadOnlyList<SchoolYear> years,
        CancellationToken cancellationToken)
    {
        if (await db.CommunicationMessages.AnyAsync(cancellationToken))
        {
            return;
        }

        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        if (pupils.Count == 0)
        {
            return;
        }

        ApplyYearNames(pupils, years);
        var yearName = tenant.Slug.Value == "oak" ? "Year 3" : "Year 10";
        var yearPupils = pupils.Where(p => MatchesYear(p, years, yearName)).ToList();
        if (yearPupils.Count == 0)
        {
            yearPupils = pupils;
            yearName = pupils[0].YearGroup ?? yearName;
        }

        if (!await db.TeachingGroups.AnyAsync(g => g.GroupType == GroupTypes.Year, cancellationToken))
        {
            var cohort = TeachingGroup.Create($"{yearName} cohort", $"{yearName}-COH", GroupTypes.Year, yearName);
            db.TeachingGroups.Add(cohort);
            foreach (var pupil in yearPupils)
            {
                db.GroupMemberships.Add(cohort.AddMember(pupil.Id));
            }
        }

        var list = CustomRecipientList.Create(
            tenant.Slug.Value == "oak" ? "Year 3 families" : "Year 10 families",
            yearPupils.Select(p => p.Id).ToList(),
            adminUserId);
        db.CustomRecipientLists.Add(list);
        foreach (var member in list.Members)
        {
            db.CustomRecipientMembers.Add(member);
        }

        var links = await db.PupilContactLinks.ToListAsync(cancellationToken);
        var contacts = await db.Contacts.ToListAsync(cancellationToken);
        var resolved = CommunicationAudienceResolver.ResolveContacts(
            yearPupils.Select(p => p.Id).ToList(),
            links,
            contacts,
            CommunicationChannels.Email);
        if (resolved.Count > 0)
        {
            var message = CommunicationMessage.Draft(
                CommunicationChannels.Email,
                "Inset day reminder",
                "School is closed to pupils on Friday.",
                CommunicationAudienceTypes.Year,
                yearName,
                adminUserId);
            message.Queue(resolved.Select(r => new CommunicationRecipientDraft(r.ContactId, r.PupilId, r.Address)).ToList());
            foreach (var recipient in message.Recipients)
            {
                if (recipient.HasAddress)
                {
                    recipient.MarkSent();
                }
                else
                {
                    recipient.MarkSkipped("No address for this channel.");
                }
            }

            message.CompleteDispatch();
            db.CommunicationMessages.Add(message);
            foreach (var recipient in message.Recipients)
            {
                db.CommunicationRecipients.Add(recipient);
            }
        }

        var starts = DateTimeOffset.UtcNow.Date.AddDays(14).AddHours(15);
        var schoolEvent = SchoolEvent.Create(
            tenant.Slug.Value == "oak" ? "Football club" : "Parents’ evening",
            tenant.Slug.Value == "oak" ? SchoolEventTypes.Club : SchoolEventTypes.ParentsEvening,
            starts,
            starts.AddHours(1),
            tenant.Slug.Value == "oak" ? "Playing field" : "Hall",
            adminUserId);
        schoolEvent.AssignPupils([yearPupils[0].Id]);
        schoolEvent.RecordConsent(yearPupils[0].Id, EventConsentStatuses.Granted);
        db.SchoolEvents.Add(schoolEvent);
        foreach (var assignment in schoolEvent.Assignments)
        {
            db.EventAssignments.Add(assignment);
        }

        var year = TrackerCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow);
        var priority = ImprovementPriority.Open(
            "Improve writing outcomes",
            "Lesson observations focus on modelled writing and feedback.",
            year,
            adminUserId);
        db.ImprovementPriorities.Add(priority);

        var teacher = await db.Staff.OrderBy(s => s.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (teacher is not null)
        {
            db.LessonObservations.Add(LessonObservation.Record(
                teacher.Id,
                adminUserId,
                priority.Id,
                DateTimeOffset.UtcNow.AddDays(-5),
                tenant.Slug.Value == "oak" ? "Writing" : "English",
                yearName,
                ObservationJudgements.Good,
                "Clear learning objective and modelled writing on the board."));
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded Phase 6 communicate, events, and observe for {Slug}.", tenant.Slug.Value);
    }

    private async Task BackfillPupilYearsAsync(
        SchoolDbContext db,
        IReadOnlyList<SchoolYear> years,
        CancellationToken cancellationToken)
    {
        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        var changed = false;
        foreach (var pupil in pupils.Where(item => item.YearId is null))
        {
            var yearName = pupil.Upn switch
            {
                "A123456789012" or "A123456789013" or "A123456789014" => "Year 3",
                "B987654321098" or "B987654321099" => "Year 10",
                "B987654321100" => "Year 7",
                "B987654321101" => "Year 12",
                _ => null
            };
            if (yearName is null)
            {
                continue;
            }

            var year = years.FirstOrDefault(item =>
                string.Equals(item.Name, yearName, StringComparison.OrdinalIgnoreCase));
            if (year is null)
            {
                continue;
            }

            pupil.AssignGroups(year.Id, pupil.RegistrationGroup, year.Name);
            changed = true;
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Backfilled pupil YearId values from demo UPNs.");
        }
    }

    private static SchoolYear RequireYear(IReadOnlyList<SchoolYear> years, string name) =>
        years.FirstOrDefault(year => string.Equals(year.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Demo year '{name}' was not found for the school's country.");

    private static bool MatchesYear(Pupil pupil, IReadOnlyList<SchoolYear> years, string name)
    {
        var year = years.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        return year is not null && pupil.YearId == year.Id;
    }

    private static void ApplyYearNames(IEnumerable<Pupil> pupils, IReadOnlyList<SchoolYear> years)
    {
        var lookup = years.ToDictionary(year => year.Id, year => year.Name);
        foreach (var pupil in pupils)
        {
            pupil.ApplyYearName(
                pupil.YearId is Guid id && lookup.TryGetValue(id, out var name) ? name : null);
        }
    }
}
