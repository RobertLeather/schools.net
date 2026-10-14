using SchoolsNet.Api.Endpoints;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Api.Tests.Tenancy;

public sealed class CountryEndpointTests
{
    [Fact]
    public void Country_endpoint_mapper_is_a_public_extension()
    {
        Assert.NotNull(typeof(CountryEndpoints).GetMethod(nameof(CountryEndpoints.MapCountryEndpoints)));
    }

    [Fact]
    public void Program_and_endpoint_sources_declare_country_routes()
    {
        var root = RepoRoot();
        var program = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Program.cs"));
        Assert.Contains("MapCountryEndpoints()", program);

        var source = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Endpoints", "CountryEndpoints.cs"));
        Assert.Contains("MapGroup(\"/countries\")", source);
        Assert.Contains("MapGet(\"/\", ListAsync)", source);
        Assert.Contains("MapPost(\"/\", CreateAsync)", source);
        Assert.Contains("MapGet(\"/{id:guid}\", GetAsync)", source);
        Assert.Contains("MapPut(\"/{id:guid}\", UpdateAsync)", source);
        Assert.Contains("MapDelete(\"/{id:guid}\", DeleteAsync)", source);
    }

    [Fact]
    public void Language_crud_uses_guid_route_ids_and_country_id()
    {
        var root = RepoRoot();
        var program = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Program.cs"));
        Assert.Contains("MapLanguageEndpoints()", program);

        var source = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Api", "Endpoints", "LanguageEndpoints.cs"));
        Assert.Contains("MapGroup(\"/languages\")", source);
        Assert.Contains("MapGet(\"/\", ListAsync)", source);
        Assert.Contains("MapPost(\"/\", CreateAsync)", source);
        Assert.Contains("MapGet(\"/{id:guid}\", GetAsync)", source);
        Assert.Contains("MapPut(\"/{id:guid}\", UpdateAsync)", source);
        Assert.Contains("MapDelete(\"/{id:guid}\", DeleteAsync)", source);
        Assert.Contains("CreateLanguageCommand(body.CountryId", source);
        Assert.Equal(typeof(Guid), typeof(LanguageDto).GetProperty(nameof(LanguageDto.Id))!.PropertyType);
        Assert.Equal(typeof(Guid), typeof(LanguageDto).GetProperty(nameof(LanguageDto.CountryId))!.PropertyType);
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
