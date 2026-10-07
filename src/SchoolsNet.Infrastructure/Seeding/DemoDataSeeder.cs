using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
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
            slug: "oak",
            name: "Oak Primary",
            phase: SchoolPhase.Primary,
            cancellationToken);

        await EnsureDemoTenantAsync(
            tenants,
            provisioner,
            schoolFactory,
            hasher,
            slug: "river",
            name: "River Secondary",
            phase: SchoolPhase.Secondary,
            cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureDemoTenantAsync(
        ITenantRepository tenants,
        ISchoolDbProvisioner provisioner,
        ISchoolDbContextFactory schoolFactory,
        IPasswordHasher hasher,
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

        await provisioner.CreateDatabaseAsync(tenant.DatabaseName, cancellationToken);
        await provisioner.MigrateSchoolSchemaAsync(tenant.DatabaseName, cancellationToken);
        await SeedSchoolDataAsync(schoolFactory, hasher, tenant, cancellationToken);
    }

    private async Task SeedSchoolDataAsync(
        ISchoolDbContextFactory schoolFactory,
        IPasswordHasher hasher,
        Tenant tenant,
        CancellationToken cancellationToken)
    {
        await using var db = schoolFactory.Create(tenant.DatabaseName);

        if (!await db.Roles.AnyAsync(cancellationToken))
        {
            db.Roles.AddRange(SchoolRole.SeedBuiltIn());
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded roles for {Slug}.", tenant.Slug.Value);
        }

        if (!await db.Modules.AnyAsync(cancellationToken))
        {
            db.Modules.AddRange(ModuleRegistration.SeedBuiltIn());
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded modules for {Slug}.", tenant.Slug.Value);
        }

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
            SeedPeople(db, tenant.Slug.Value, admin.Id);
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded sample people for {Slug}.", tenant.Slug.Value);
        }

        await SeedSandboxIdpAsync(db, cancellationToken);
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

    private static void SeedPeople(SchoolDbContext db, string slug, Guid adminUserId)
    {
        // Distinct rows per tenant so isolation tests can prove database separation.
        if (slug == "oak")
        {
            var pupil = Pupil.Create(
                PersonName.Create("Alice", "Oakley", "Ali"),
                dateOfBirth: new DateOnly(2016, 3, 12),
                upn: "A123456789012",
                yearGroup: "Y3",
                registrationGroup: "3A");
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

        var riverPupil = Pupil.Create(
            PersonName.Create("Bob", "Rivers", "Bobby"),
            dateOfBirth: new DateOnly(2011, 8, 4),
            upn: "B987654321098",
            yearGroup: "Y10",
            registrationGroup: "10B");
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
}
