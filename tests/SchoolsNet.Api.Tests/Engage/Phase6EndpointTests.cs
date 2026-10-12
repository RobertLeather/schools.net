using SchoolsNet.Api.Endpoints;

namespace SchoolsNet.Api.Tests.Engage;

/// <summary>TEST-03: Phase 6 Communicate, Events, Observe, and MAT dashboard endpoints are mapped.</summary>
public sealed class Phase6EndpointTests
{
    [Fact]
    public void Communicate_events_observe_and_mat_endpoint_mappers_are_public_extensions()
    {
        Assert.NotNull(typeof(CommunicateEndpoints).GetMethod(nameof(CommunicateEndpoints.MapCommunicateEndpoints)));
        Assert.NotNull(typeof(EventEndpoints).GetMethod(nameof(EventEndpoints.MapEventEndpoints)));
        Assert.NotNull(typeof(ObserveEndpoints).GetMethod(nameof(ObserveEndpoints.MapObserveEndpoints)));
        Assert.NotNull(typeof(MatDashboardEndpoints).GetMethod(nameof(MatDashboardEndpoints.MapMatDashboardEndpoints)));
    }

    [Fact]
    public void Program_and_endpoint_sources_declare_phase6_routes()
    {
        var root = RepoRoot();
        var program = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Program.cs"));
        Assert.Contains("MapCommunicateEndpoints()", program);
        Assert.Contains("MapEventEndpoints()", program);
        Assert.Contains("MapObserveEndpoints()", program);
        Assert.Contains("MapMatDashboardEndpoints()", program);

        var endpoints = Path.Combine(root, "src", "SchoolsNet.Api", "Endpoints");
        Assert.Contains("MapGroup(\"/communicate\")", File.ReadAllText(Path.Combine(endpoints, "CommunicateEndpoints.cs")));
        Assert.Contains("MapGroup(\"/events\")", File.ReadAllText(Path.Combine(endpoints, "EventEndpoints.cs")));
        Assert.Contains("MapGroup(\"/observe\")", File.ReadAllText(Path.Combine(endpoints, "ObserveEndpoints.cs")));
        Assert.Contains("MapGroup(\"/mat\")", File.ReadAllText(Path.Combine(endpoints, "MatDashboardEndpoints.cs")));
        Assert.Contains("MapGet(\"/dashboard\"", File.ReadAllText(Path.Combine(endpoints, "MatDashboardEndpoints.cs")));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SchoolsNet.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }
}
