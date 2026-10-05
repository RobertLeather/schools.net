using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

public sealed class UserRoleAssignment : Entity
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }

    private UserRoleAssignment()
    {
    }

    private UserRoleAssignment(Guid id, Guid userId, Guid roleId) : base(id)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public static UserRoleAssignment Create(Guid userId, Guid roleId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (roleId == Guid.Empty)
        {
            throw new ArgumentException("Role id is required.", nameof(roleId));
        }

        return new UserRoleAssignment(Guid.CreateVersion7(), userId, roleId);
    }
}
