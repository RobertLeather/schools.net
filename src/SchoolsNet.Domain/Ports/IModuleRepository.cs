namespace SchoolsNet.Domain.Ports;

public interface IModuleRepository
{
    Task<bool> IsEnabledAsync(string moduleId, CancellationToken cancellationToken = default);
}
