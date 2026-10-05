namespace SchoolsNet.Domain.Common;

public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; }
    bool IsDeleted { get; }
}
