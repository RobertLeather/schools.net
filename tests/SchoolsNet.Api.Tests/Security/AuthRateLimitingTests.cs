using Microsoft.AspNetCore.Http;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Security;
using SchoolsNet.Application.Common;

namespace SchoolsNet.Api.Tests.Security;

/// <summary>SEC-04: login and invite endpoints are rate limited per IP and tenant.</summary>
public class AuthRateLimitingTests
{
    [Fact]
    public void Partition_key_combines_ip_and_tenant_slug()
    {
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.10");
        http.Request.Headers[ApiResults.TenantSlugHeaderName] = "Oak";

        Assert.Equal("203.0.113.10:oak", AuthRateLimiting.PartitionKey(http));
    }

    [Fact]
    public void Distinct_tenants_from_the_same_ip_use_distinct_partitions()
    {
        var oak = new DefaultHttpContext();
        oak.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.10");
        oak.Request.Headers[ApiResults.TenantSlugHeaderName] = "oak";

        var river = new DefaultHttpContext();
        river.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.10");
        river.Request.Headers[ApiResults.TenantSlugHeaderName] = "river";

        Assert.NotEqual(AuthRateLimiting.PartitionKey(oak), AuthRateLimiting.PartitionKey(river));
    }

    [Fact]
    public void Login_is_stricter_than_invite_and_both_use_a_one_minute_window()
    {
        Assert.Equal(5, AuthRateLimiting.LoginPermitLimit);
        Assert.Equal(10, AuthRateLimiting.InvitePermitLimit);
        Assert.Equal(TimeSpan.FromMinutes(1), AuthRateLimiting.Window);
        Assert.Equal("auth-login", AuthRateLimiting.LoginPolicy);
        Assert.Equal("auth-invite", AuthRateLimiting.InvitePolicy);
    }

    [Fact]
    public void Rate_limited_error_code_maps_to_429()
    {
        Assert.Equal(StatusCodes.Status429TooManyRequests, ApiResults.MapStatus(AppErrorCodes.RateLimited));
    }
}
