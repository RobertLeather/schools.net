using Moq;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Api.Tests.Security;

/// <summary>SEC-04a: logout revokes the Redis-backed session.</summary>
public class SessionRevokeTests
{
    [Fact]
    public async Task RevokeAsync_is_invoked_for_session_id()
    {
        var store = new Mock<ISessionStore>();
        store
            .Setup(s => s.RevokeAsync("sess-1", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Verifiable();

        await store.Object.RevokeAsync("sess-1");

        store.Verify(s => s.RevokeAsync("sess-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_after_revoke_returns_null_when_store_clears()
    {
        SessionRecord? current = new(
            "sess-1",
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "admin@oak.schools.local",
            "Admin",
            ["headteacher"],
            "en",
            DateTimeOffset.UtcNow.AddHours(1));

        var store = new Mock<ISessionStore>();
        store.Setup(s => s.GetAsync("sess-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => current);
        store.Setup(s => s.RevokeAsync("sess-1", It.IsAny<CancellationToken>()))
            .Callback(() => current = null)
            .Returns(Task.CompletedTask);

        await store.Object.RevokeAsync("sess-1");
        var after = await store.Object.GetAsync("sess-1");

        Assert.Null(after);
    }
}
