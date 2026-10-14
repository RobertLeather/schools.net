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
        Assert.Contains("YearId", fields);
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

    [Fact]
    public void FilterPupil_nulls_fields_the_role_cannot_see()
    {
        var dto = new SchoolsNet.Application.People.PupilDto(
            Guid.CreateVersion7(),
            "Alice",
            "Oakley",
            "Ali",
            new DateOnly(2016, 3, 12),
            "A123456789012",
            Guid.CreateVersion7(),
            "Y3",
            "3A",
            "active",
            "SEN support",
            "secret");

        var teacher = RoleFieldFilter.FilterPupil(dto, [RoleNames.Teacher]);
        Assert.Null(teacher.Upn);
        Assert.Null(teacher.SendFlags);
        Assert.Null(teacher.SafeguardingNotes);
        Assert.Equal("Alice", teacher.GivenName);

        var dsl = RoleFieldFilter.FilterPupil(dto, [RoleNames.Dsl]);
        Assert.Equal("A123456789012", dsl.Upn);
        Assert.Equal("secret", dsl.SafeguardingNotes);
    }
}
