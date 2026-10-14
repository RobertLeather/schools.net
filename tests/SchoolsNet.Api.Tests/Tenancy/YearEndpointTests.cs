using SchoolsNet.Api.Endpoints;
using SchoolsNet.Application.Tenancy;

namespace SchoolsNet.Api.Tests.Tenancy;

public sealed class YearEndpointTests
{
    [Fact]
    public void Year_endpoints_expose_guid_crud_routes()
    {
        Assert.NotNull(typeof(YearEndpoints).GetMethod(nameof(YearEndpoints.MapYearEndpoints)));

        var root = RepoRoot();
        var program = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Program.cs"));
        Assert.Contains("MapYearEndpoints()", program);

        var source = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Endpoints", "YearEndpoints.cs"));
        Assert.Contains("MapGroup(\"/years\")", source);
        Assert.Contains("MapGet(\"/\", ListAsync)", source);
        Assert.Contains("MapPost(\"/\", CreateAsync)", source);
        Assert.Contains("MapGet(\"/{id:guid}\", GetAsync)", source);
        Assert.Contains("MapPut(\"/{id:guid}\", UpdateAsync)", source);
        Assert.Contains("MapDelete(\"/{id:guid}\", DeleteAsync)", source);
        Assert.Contains("CreateYearCommand(body.CountryId", source);
        Assert.Equal(typeof(Guid), typeof(YearDto).GetProperty(nameof(YearDto.YearId))!.PropertyType);
        Assert.Equal(typeof(Guid), typeof(YearDto).GetProperty(nameof(YearDto.CountryId))!.PropertyType);
        Assert.Equal(typeof(int), typeof(YearDto).GetProperty(nameof(YearDto.Sequence))!.PropertyType);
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
