using SchoolsNet.Domain.Audit;

namespace SchoolsNet.Domain.Ports;

public interface IAuditWriter
{
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
}
