using SchoolsNet.Domain.Modules;

namespace SchoolsNet.Domain.Ports;

public interface IModuleRepository
{
    Task<bool> IsEnabledAsync(string moduleId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken cancellationToken = default);
}
