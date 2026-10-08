using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class CensusReturnRepository : ICensusReturnRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public CensusReturnRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<CensusReturn?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var census = await Db.CensusReturns.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (census is null)
        {
            return null;
        }

        await HydrateAsync(census, cancellationToken);
        return census;
    }

    public async Task<IReadOnlyList<CensusReturn>> ListAsync(
        string? returnType,
        CancellationToken cancellationToken = default)
    {
        var query = Db.CensusReturns.AsQueryable();
        if (!string.IsNullOrWhiteSpace(returnType))
        {
            var normalised = returnType.Trim().ToLowerInvariant();
            query = query.Where(r => r.ReturnType == normalised);
        }

        var returns = await query.OrderByDescending(r => r.CreatedAt).ToListAsync(cancellationToken);
        foreach (var census in returns)
        {
            await HydrateAsync(census, cancellationToken);
        }

        return returns;
    }

    public async Task AddAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default)
    {
        Db.CensusReturns.Add(censusReturn);
        SyncChildren(censusReturn);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default)
    {
        var memberIds = censusReturn.Members.Select(m => m.Id).ToHashSet();
        var overrideIds = censusReturn.Overrides.Select(o => o.Id).ToHashSet();
        var issueIds = censusReturn.Issues.Select(i => i.Id).ToHashSet();
        Db.CensusMembers.RemoveRange(
            await Db.CensusMembers
                .Where(m => m.CensusReturnId == censusReturn.Id && !memberIds.Contains(m.Id))
                .ToListAsync(cancellationToken));
        Db.CensusOverrides.RemoveRange(
            await Db.CensusOverrides
                .Where(o => o.CensusReturnId == censusReturn.Id && !overrideIds.Contains(o.Id))
                .ToListAsync(cancellationToken));
        Db.CensusValidationIssues.RemoveRange(
            await Db.CensusValidationIssues
                .Where(i => i.CensusReturnId == censusReturn.Id && !issueIds.Contains(i.Id))
                .ToListAsync(cancellationToken));

        Db.CensusReturns.Update(censusReturn);
        SyncChildren(censusReturn);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(CensusReturn census, CancellationToken cancellationToken)
    {
        var members = await Db.CensusMembers.Where(m => m.CensusReturnId == census.Id).ToListAsync(cancellationToken);
        var overrides = await Db.CensusOverrides.Where(o => o.CensusReturnId == census.Id).ToListAsync(cancellationToken);
        var issues = await Db.CensusValidationIssues.Where(i => i.CensusReturnId == census.Id).ToListAsync(cancellationToken);
        census.Hydrate(members, overrides, issues);
    }

    private void SyncChildren(CensusReturn census)
    {
        foreach (var member in census.Members)
        {
            if (Db.Entry(member).State == EntityState.Detached)
            {
                Db.CensusMembers.Add(member);
            }
        }

        foreach (var ov in census.Overrides)
        {
            if (Db.Entry(ov).State == EntityState.Detached)
            {
                Db.CensusOverrides.Add(ov);
            }
        }

        var existingIssues = Db.CensusValidationIssues.Local.Where(i => i.CensusReturnId == census.Id).ToList();
        foreach (var issue in existingIssues)
        {
            if (census.Issues.All(i => i.Id != issue.Id))
            {
                Db.CensusValidationIssues.Remove(issue);
            }
        }

        foreach (var issue in census.Issues)
        {
            if (Db.Entry(issue).State == EntityState.Detached)
            {
                Db.CensusValidationIssues.Add(issue);
            }
        }
    }
}
