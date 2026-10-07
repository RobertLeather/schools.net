using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Behaviour;

public sealed class BehaviourInvolvement : Entity
{
    public Guid IncidentId { get; private set; }
    public Guid PupilId { get; private set; }
    public string Role { get; private set; } = InvolvementRoles.Subject;

    private BehaviourInvolvement()
    {
    }

    private BehaviourInvolvement(Guid id, Guid incidentId, Guid pupilId, string role) : base(id)
    {
        IncidentId = incidentId;
        PupilId = pupilId;
        Role = role;
    }

    public static BehaviourInvolvement Create(Guid incidentId, Guid pupilId, string role)
    {
        if (incidentId == Guid.Empty)
        {
            throw new ArgumentException("Incident id is required.", nameof(incidentId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (string.IsNullOrWhiteSpace(role) || !InvolvementRoles.IsValid(role))
        {
            throw new ArgumentException("Involvement role is not recognised.", nameof(role));
        }

        return new BehaviourInvolvement(
            Guid.CreateVersion7(),
            incidentId,
            pupilId,
            role.Trim().ToLowerInvariant());
    }
}
