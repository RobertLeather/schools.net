using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.People;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.People;

/// <summary>REC-04 / SEC-02: pupil read paths apply role field filters.</summary>
public class RoleFilteredPupilReadTests
{
    [Fact]
    public async Task Teacher_does_not_receive_upn_or_safeguarding_notes()
    {
        var pupil = Pupil.Create(
            PersonName.Create("Alice", "Oakley", "Ali"),
            dateOfBirth: new DateOnly(2016, 3, 12),
            upn: "A123456789012",
            yearGroup: "Y3");
        pupil.SetProtectedInformation("SEN support", "DSL-only note");

        var repo = new Mock<IPupilRepository>();
        repo.Setup(r => r.GetByIdAsync(pupil.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pupil);

        var handler = new GetPupilHandler(ResolvedTenant(), UserWithRoles(RoleNames.Teacher), repo.Object);
        var result = await handler.HandleAsync(new GetPupilQuery(pupil.Id));

        Assert.True(result.Succeeded);
        Assert.Equal("Alice", result.Value!.GivenName);
        Assert.Equal("Y3", result.Value.YearGroup);
        Assert.Null(result.Value.YearId);
        Assert.Null(result.Value.Upn);
        Assert.Null(result.Value.SendFlags);
        Assert.Null(result.Value.SafeguardingNotes);
    }

    [Fact]
    public async Task Dsl_receives_protected_and_admin_fields()
    {
        var pupil = Pupil.Create(
            PersonName.Create("Alice", "Oakley"),
            upn: "A123456789012");
        pupil.SetProtectedInformation("EHCP", "Restricted");

        var repo = new Mock<IPupilRepository>();
        repo.Setup(r => r.GetByIdAsync(pupil.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pupil);

        var handler = new GetPupilHandler(ResolvedTenant(), UserWithRoles(RoleNames.Dsl), repo.Object);
        var result = await handler.HandleAsync(new GetPupilQuery(pupil.Id));

        Assert.True(result.Succeeded);
        Assert.Equal("A123456789012", result.Value!.Upn);
        Assert.Equal("EHCP", result.Value.SendFlags);
        Assert.Equal("Restricted", result.Value.SafeguardingNotes);
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        return tenant.Object;
    }

    private static ICurrentUser UserWithRoles(params string[] roles)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Roles).Returns(roles);
        return user.Object;
    }
}
