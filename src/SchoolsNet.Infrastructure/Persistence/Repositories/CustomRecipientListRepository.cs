using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class CustomRecipientListRepository : ICustomRecipientListRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public CustomRecipientListRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<CustomRecipientList?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var list = await Db.CustomRecipientLists.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (list is null)
        {
            return null;
        }

        await HydrateAsync(list, cancellationToken);
        return list;
    }

    public async Task<IReadOnlyList<CustomRecipientList>> ListAsync(CancellationToken cancellationToken = default)
    {
        var lists = await Db.CustomRecipientLists
            .OrderBy(l => l.Name)
            .ToListAsync(cancellationToken);
        await HydrateManyAsync(lists, cancellationToken);
        return lists;
    }

    public async Task AddAsync(CustomRecipientList list, CancellationToken cancellationToken = default)
    {
        Db.CustomRecipientLists.Add(list);
        SyncChildren(list);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CustomRecipientList list, CancellationToken cancellationToken = default)
    {
        Db.CustomRecipientLists.Update(list);
        SyncChildren(list);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(CustomRecipientList list, CancellationToken cancellationToken)
    {
        var members = await Db.CustomRecipientMembers
            .Where(m => m.ListId == list.Id)
            .ToListAsync(cancellationToken);
        list.Hydrate(members);
    }

    private async Task HydrateManyAsync(IReadOnlyList<CustomRecipientList> lists, CancellationToken cancellationToken)
    {
        if (lists.Count == 0)
        {
            return;
        }

        var ids = lists.Select(l => l.Id).ToList();
        var members = await Db.CustomRecipientMembers
            .Where(m => ids.Contains(m.ListId))
            .ToListAsync(cancellationToken);
        var byList = members.GroupBy(m => m.ListId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var list in lists)
        {
            list.Hydrate(byList.GetValueOrDefault(list.Id) ?? []);
        }
    }

    private void SyncChildren(CustomRecipientList list)
    {
        foreach (var member in list.Members)
        {
            if (Db.Entry(member).State == EntityState.Detached)
            {
                Db.CustomRecipientMembers.Add(member);
            }
        }
    }
}
