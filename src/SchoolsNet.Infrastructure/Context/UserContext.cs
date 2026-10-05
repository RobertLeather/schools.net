using SchoolsNet.Application.Abstractions;

namespace SchoolsNet.Infrastructure.Context;

/// <summary>
/// Scoped user ambient state; set by API middleware after session resolution.
/// </summary>
public sealed class UserContext : ICurrentUser
{
    private readonly HashSet<string> _roles = new(StringComparer.OrdinalIgnoreCase);

    public Guid? UserId { get; set; }

    public string? Email { get; set; }

    public string? DisplayName { get; set; }

    public string PreferredLanguage { get; set; } = "en";

    public IReadOnlyCollection<string> Roles => _roles;

    public bool IsAuthenticated => UserId.HasValue && !string.IsNullOrWhiteSpace(Email);

    public void SetRoles(IEnumerable<string> roles)
    {
        _roles.Clear();
        foreach (var role in roles)
        {
            if (!string.IsNullOrWhiteSpace(role))
            {
                _roles.Add(role.Trim());
            }
        }
    }

    public bool IsInRole(string role) =>
        !string.IsNullOrWhiteSpace(role) && _roles.Contains(role.Trim());
}
