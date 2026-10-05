using SchoolsNet.Application.Abstractions;

namespace SchoolsNet.Infrastructure.Persistence;

public sealed class SchoolDbContextAccessor : ISchoolDbContextAccessor, IAsyncDisposable, IDisposable
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ISchoolDbContextFactory _factory;
    private SchoolDbContext? _dbContext;

    public SchoolDbContextAccessor(ICurrentTenant currentTenant, ISchoolDbContextFactory factory)
    {
        _currentTenant = currentTenant;
        _factory = factory;
    }

    public SchoolDbContext DbContext
    {
        get
        {
            if (_dbContext is not null)
            {
                return _dbContext;
            }

            if (!_currentTenant.IsResolved || string.IsNullOrWhiteSpace(_currentTenant.DatabaseName))
            {
                throw new InvalidOperationException(
                    "Cannot open a school database because the current tenant is not resolved.");
            }

            _dbContext = _factory.Create(_currentTenant.DatabaseName);
            return _dbContext;
        }
    }

    public void Dispose() => _dbContext?.Dispose();

    public ValueTask DisposeAsync()
    {
        if (_dbContext is null)
        {
            return ValueTask.CompletedTask;
        }

        return _dbContext.DisposeAsync();
    }
}
