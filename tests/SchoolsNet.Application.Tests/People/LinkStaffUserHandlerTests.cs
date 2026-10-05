using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.People;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.People;

/// <summary>REC-03: staff can be linked to a school user account.</summary>
public class LinkStaffUserHandlerTests
{
    [Fact]
    public async Task Links_staff_to_an_existing_user_account()
    {
        var staff = StaffMember.Create(PersonName.Create("Dave", "Oakstaff"), email: "dave@oak.schools.local");
        var user = UserAccount.CreateLocal("dave@oak.schools.local", "Dave Oakstaff", "hash", "en");

        var staffRepo = new Mock<IStaffRepository>();
        staffRepo.Setup(r => r.GetByIdAsync(staff.Id, It.IsAny<CancellationToken>())).ReturnsAsync(staff);
        staffRepo.Setup(r => r.UpdateAsync(staff, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);

        var current = new Mock<ICurrentUser>();
        current.SetupGet(u => u.IsAuthenticated).Returns(true);
        current.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        current.SetupGet(u => u.Email).Returns("admin@oak.schools.local");
        current.SetupGet(u => u.Roles).Returns([RoleNames.Headteacher]);

        var handler = new LinkStaffUserHandler(tenant.Object, current.Object, staffRepo.Object, users.Object, audit.Object);
        var result = await handler.HandleAsync(new LinkStaffUserCommand(staff.Id, user.Id));

        Assert.True(result.Succeeded);
        Assert.Equal(user.Id, result.Value!.UserAccountId);
        Assert.Equal(user.Id, staff.UserAccountId);
    }
}
