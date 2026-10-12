using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class CommunicationMessageRepository : ICommunicationMessageRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public CommunicationMessageRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<CommunicationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var message = await Db.CommunicationMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null)
        {
            return null;
        }

        await HydrateAsync(message, cancellationToken);
        return message;
    }

    public async Task<IReadOnlyList<CommunicationMessage>> ListAsync(CancellationToken cancellationToken = default)
    {
        var messages = await Db.CommunicationMessages
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
        await HydrateManyAsync(messages, cancellationToken);
        return messages;
    }

    public async Task AddAsync(CommunicationMessage message, CancellationToken cancellationToken = default)
    {
        Db.CommunicationMessages.Add(message);
        SyncChildren(message);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CommunicationMessage message, CancellationToken cancellationToken = default)
    {
        Db.CommunicationMessages.Update(message);
        SyncChildren(message);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(CommunicationMessage message, CancellationToken cancellationToken)
    {
        var recipients = await Db.CommunicationRecipients
            .Where(r => r.MessageId == message.Id)
            .ToListAsync(cancellationToken);
        message.Hydrate(recipients);
    }

    private async Task HydrateManyAsync(IReadOnlyList<CommunicationMessage> messages, CancellationToken cancellationToken)
    {
        if (messages.Count == 0)
        {
            return;
        }

        var ids = messages.Select(m => m.Id).ToList();
        var recipients = await Db.CommunicationRecipients
            .Where(r => ids.Contains(r.MessageId))
            .ToListAsync(cancellationToken);
        var byMessage = recipients.GroupBy(r => r.MessageId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var message in messages)
        {
            message.Hydrate(byMessage.GetValueOrDefault(message.Id) ?? []);
        }
    }

    private void SyncChildren(CommunicationMessage message)
    {
        foreach (var recipient in message.Recipients)
        {
            if (Db.Entry(recipient).State == EntityState.Detached)
            {
                Db.CommunicationRecipients.Add(recipient);
            }
        }
    }
}
