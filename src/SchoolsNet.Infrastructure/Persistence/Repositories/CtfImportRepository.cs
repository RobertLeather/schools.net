using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class CtfImportRepository : ICtfImportRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public CtfImportRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<CtfImport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var import = await Db.CtfImports.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (import is null)
        {
            return null;
        }

        var conflicts = await Db.CtfConflicts.Where(c => c.ImportId == import.Id).ToListAsync(cancellationToken);
        import.HydrateConflicts(conflicts);
        return import;
    }

    public async Task<IReadOnlyList<CtfImport>> ListAsync(CancellationToken cancellationToken = default)
    {
        var imports = await Db.CtfImports.OrderByDescending(i => i.ImportedAt).ToListAsync(cancellationToken);
        if (imports.Count == 0)
        {
            return imports;
        }

        var ids = imports.Select(i => i.Id).ToList();
        var conflicts = await Db.CtfConflicts.Where(c => ids.Contains(c.ImportId)).ToListAsync(cancellationToken);
        var byImport = conflicts.GroupBy(c => c.ImportId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var import in imports)
        {
            import.HydrateConflicts(byImport.GetValueOrDefault(import.Id) ?? []);
        }

        return imports;
    }

    public async Task AddAsync(CtfImport import, CancellationToken cancellationToken = default)
    {
        Db.CtfImports.Add(import);
        foreach (var conflict in import.Conflicts)
        {
            if (Db.Entry(conflict).State == EntityState.Detached)
            {
                Db.CtfConflicts.Add(conflict);
            }
        }

        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CtfImport import, CancellationToken cancellationToken = default)
    {
        Db.CtfImports.Update(import);
        foreach (var conflict in import.Conflicts)
        {
            if (Db.Entry(conflict).State == EntityState.Detached)
            {
                Db.CtfConflicts.Add(conflict);
            }
        }

        await Db.SaveChangesAsync(cancellationToken);
    }
}
