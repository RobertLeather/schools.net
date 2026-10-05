using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

public sealed class SchoolRole : Entity
{
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;

    private SchoolRole()
    {
    }

    private SchoolRole(Guid id, string name, string description) : base(id)
    {
        Name = name;
        Description = description;
    }

    public static SchoolRole Create(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Role name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Role description is required.", nameof(description));
        }

        return new SchoolRole(Guid.CreateVersion7(), name.Trim(), description.Trim());
    }

    public static IReadOnlyList<SchoolRole> SeedBuiltIn() =>
    [
        Create(RoleNames.PlatformOperator, "Platform operator with cross-tenant administrative access."),
        Create(RoleNames.MatLeader, "Multi-academy trust leader with authorised cross-school aggregate access."),
        Create(RoleNames.Headteacher, "Headteacher with whole-school leadership access."),
        Create(RoleNames.Slt, "Senior leadership team member."),
        Create(RoleNames.SchoolBusinessManager, "School business manager with admin and returns access."),
        Create(RoleNames.Teacher, "Classroom teacher with teaching-appropriate pupil access."),
        Create(RoleNames.Staff, "General school staff member."),
        Create(RoleNames.SenCo, "Special educational needs coordinator."),
        Create(RoleNames.Dsl, "Designated safeguarding lead."),
        Create(RoleNames.Parent, "Parent or carer (limited until parent apps phase).")
    ];
}
