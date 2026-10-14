using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Auth;

public sealed class GetMeHandlerTests
{
    [Fact]
    public async Task Me_includes_preferred_theme_from_user_record()
    {
        var user = UserAccount.CreateLocal("admin@oak.schools.local", "Ada", "hash");
        user.SetPreferredTheme(UiThemes.Dark);

        var current = new Mock<ICurrentUser>();
        current.SetupGet(u => u.IsAuthenticated).Returns(true);
        current.SetupGet(u => u.UserId).Returns(user.Id);
        current.SetupGet(u => u.Email).Returns(user.Email);
        current.SetupGet(u => u.DisplayName).Returns(user.DisplayName);
        current.SetupGet(u => u.PreferredLanguage).Returns(user.PreferredLanguage);
        current.SetupGet(u => u.Roles).Returns([RoleNames.Headteacher]);

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.GetByIdAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await new GetMeHandler(current.Object, users.Object).HandleAsync(new GetMeQuery());

        Assert.True(result.Succeeded);
        Assert.Equal(UiThemes.Dark, result.Value!.PreferredTheme);
        Assert.Equal("en", result.Value.PreferredLanguage);
    }

    [Fact]
    public async Task Me_fails_when_unauthenticated()
    {
        var current = new Mock<ICurrentUser>();
        current.SetupGet(u => u.IsAuthenticated).Returns(false);

        var result = await new GetMeHandler(current.Object, Mock.Of<ISchoolUserRepository>())
            .HandleAsync(new GetMeQuery());

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Unauthorized, result.ErrorCode);
    }
}
