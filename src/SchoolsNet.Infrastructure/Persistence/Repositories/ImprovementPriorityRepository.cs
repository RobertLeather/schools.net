using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Observe;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class ImprovementPriorityRepository : IImprovementPriorityRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public ImprovementPriorityRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<ImprovementPriority?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.ImprovementPriorities.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ImprovementPriority>> ListAsync(
        string? academicYear,
        CancellationToken cancellationToken = default)
    {
        var query = Db.ImprovementPriorities.AsQueryable();
        if (!string.IsNullOrWhiteSpace(academicYear))
        {
            query = query.Where(p => p.AcademicYear == academicYear);
        }

        return await query
            .OrderBy(p => p.Status)
            .ThenBy(p => p.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ImprovementPriority priority, CancellationToken cancellationToken = default)
    {
        Db.ImprovementPriorities.Add(priority);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(ImprovementPriority priority, CancellationToken cancellationToken = default)
    {
        Db.ImprovementPriorities.Update(priority);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
