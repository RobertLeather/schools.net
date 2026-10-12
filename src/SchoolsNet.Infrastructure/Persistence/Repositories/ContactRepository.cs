using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class ContactRepository : IContactRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public ContactRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Contacts.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.Contacts.OrderBy(c => c.Name.FamilyName).ThenBy(c => c.Name.GivenName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Contact>> GetByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return [];
        }

        return await Db.Contacts.Where(c => idList.Contains(c.Id)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PupilContactLink>> ListPupilLinksAsync(
        CancellationToken cancellationToken = default) =>
        await Db.PupilContactLinks
            .OrderBy(l => l.PupilId)
            .ThenBy(l => l.Priority)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        Db.Contacts.Add(contact);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        Db.Contacts.Update(contact);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
