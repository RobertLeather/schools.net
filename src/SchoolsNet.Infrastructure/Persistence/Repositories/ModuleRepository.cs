using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class ModuleRepository : IModuleRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public ModuleRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    public async Task<bool> IsEnabledAsync(string moduleId, CancellationToken cancellationToken = default)
    {
        var normalised = moduleId.Trim().ToLowerInvariant();
        var module = await _accessor.DbContext.Modules
            .FirstOrDefaultAsync(m => m.ModuleId == normalised, cancellationToken);
        return module is { IsEnabled: true };
    }

    public async Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken cancellationToken = default) =>
        await _accessor.DbContext.Modules
            .OrderBy(m => m.ModuleId)
            .ToListAsync(cancellationToken);
}
