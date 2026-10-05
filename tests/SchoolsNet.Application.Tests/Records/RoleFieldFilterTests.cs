using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Application.Tests.Records;

public class RoleFieldFilterTests
{
    [Fact]
    public void Teacher_sees_teaching_fields()
    {
        var fields = RoleFieldFilter.GetVisiblePupilFields([RoleNames.Teacher]);

        Assert.Contains("GivenName", fields);
        Assert.Contains("FamilyName", fields);
        Assert.Contains("YearGroup", fields);
        Assert.Contains("RegistrationGroup", fields);
        Assert.DoesNotContain("Upn", fields);
        Assert.DoesNotContain("SafeguardingNotes", fields);
    }

    [Fact]
    public void SchoolBusinessManager_sees_admin_fields()
    {
        var fields = RoleFieldFilter.GetVisiblePupilFields([RoleNames.SchoolBusinessManager]);

        Assert.Contains("Upn", fields);
        Assert.Contains("DateOfBirth", fields);
        Assert.DoesNotContain("SafeguardingNotes", fields);
    }

    [Fact]
    public void Dsl_sees_protected_fields()
    {
        var fields = RoleFieldFilter.GetVisiblePupilFields([RoleNames.Dsl]);

        Assert.Contains("SafeguardingNotes", fields);
        Assert.Contains("SendFlags", fields);
        Assert.Contains("Upn", fields);
    }

    [Fact]
    public void Unknown_role_gets_teaching_baseline_only()
    {
        var fields = RoleFieldFilter.GetVisiblePupilFields(["unknown_role"]);

        Assert.Contains("GivenName", fields);
        Assert.DoesNotContain("Upn", fields);
        Assert.DoesNotContain("SafeguardingNotes", fields);
    }
}
