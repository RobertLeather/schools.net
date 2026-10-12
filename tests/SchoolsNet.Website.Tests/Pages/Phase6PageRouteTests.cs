using System.Reflection;
using Microsoft.AspNetCore.Components;
using SchoolsNet.Website.Components.Pages;

namespace SchoolsNet.Website.Tests.Pages;

/// <summary>TEST-03: Phase 6 engagement pages are routed under /mis.</summary>
public sealed class Phase6PageRouteTests
{
    [Fact]
    public void Communicate_events_observe_and_mat_pages_are_routed_under_mis()
    {
        Assert.Contains("/mis/communicate", RoutesOf<Communicate>());
        Assert.Contains("/mis/events", RoutesOf<SchoolEvents>());
        Assert.Contains("/mis/observe", RoutesOf<Observe>());
        Assert.Contains("/mis/mat", RoutesOf<MatDashboard>());
    }

    private static IEnumerable<string> RoutesOf<T>() =>
        typeof(T).GetCustomAttributes<RouteAttribute>(inherit: true).Select(a => a.Template ?? string.Empty);
}
