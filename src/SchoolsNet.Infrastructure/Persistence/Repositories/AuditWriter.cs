using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class AuditWriter : IAuditWriter
{
    private readonly ISchoolDbContextAccessor _accessor;

    public AuditWriter(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    public async Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        _accessor.DbContext.AuditEvents.Add(auditEvent);
        await _accessor.DbContext.SaveChangesAsync(cancellationToken);
    }
}
