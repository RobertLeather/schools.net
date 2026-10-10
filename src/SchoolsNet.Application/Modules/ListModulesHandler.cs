using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Modules;

public sealed record ModuleDto(string Id, string Title, bool IsEnabled);

public sealed record ListModulesQuery;

public sealed class ListModulesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;

    public ListModulesHandler(ICurrentTenant currentTenant, ICurrentUser currentUser, IModuleRepository modules)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
    }

    public async Task<Result<IReadOnlyList<ModuleDto>>> HandleAsync(
        ListModulesQuery query,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<IReadOnlyList<ModuleDto>>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        var modules = await _modules.ListAsync(cancellationToken);
        var dtos = modules
            .OrderBy(m => m.Title)
            .Select(m => new ModuleDto(m.ModuleId, m.Title, m.IsEnabled))
            .ToList();
        return Result.Success<IReadOnlyList<ModuleDto>>(dtos);
    }
}
