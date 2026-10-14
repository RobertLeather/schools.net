using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Auth;

public sealed class UpdatePreferredThemeHandlerTests
{
    [Fact]
    public async Task Updates_theme_on_user_record()
    {
        var user = UserAccount.CreateLocal("teacher@oak.schools.local", "Pat", "hash");
        var current = Authenticated(user);
        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.GetByIdAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        users.Setup(u => u.UpdateAsync(user, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await new UpdatePreferredThemeHandler(current, users.Object, audit.Object)
            .HandleAsync(new UpdatePreferredThemeCommand("dark"));

        Assert.True(result.Succeeded);
        Assert.Equal(UiThemes.Dark, result.Value!.PreferredTheme);
        Assert.Equal(UiThemes.Dark, user.PreferredTheme);
        users.Verify(u => u.UpdateAsync(user, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rejects_unsupported_theme()
    {
        var user = UserAccount.CreateLocal("teacher@oak.schools.local", "Pat", "hash");
        var result = await new UpdatePreferredThemeHandler(
                Authenticated(user),
                Mock.Of<ISchoolUserRepository>(),
                Mock.Of<IAuditWriter>())
            .HandleAsync(new UpdatePreferredThemeCommand("sepia"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(UiThemes.Light, user.PreferredTheme);
    }

    [Fact]
    public async Task Requires_authentication()
    {
        var current = new Mock<ICurrentUser>();
        current.SetupGet(u => u.IsAuthenticated).Returns(false);

        var result = await new UpdatePreferredThemeHandler(
                current.Object,
                Mock.Of<ISchoolUserRepository>(),
                Mock.Of<IAuditWriter>())
            .HandleAsync(new UpdatePreferredThemeCommand("dark"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Unauthorized, result.ErrorCode);
    }

    private static ICurrentUser Authenticated(UserAccount user)
    {
        var current = new Mock<ICurrentUser>();
        current.SetupGet(u => u.IsAuthenticated).Returns(true);
        current.SetupGet(u => u.UserId).Returns(user.Id);
        current.SetupGet(u => u.Email).Returns(user.Email);
        current.SetupGet(u => u.Roles).Returns([RoleNames.Teacher]);
        return current.Object;
    }
}
