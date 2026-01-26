using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Platform.Core.Outbox;

public sealed class OutboxAdminService(IKokenzDb db) : IOutboxAdmin
{
    public async Task<IReadOnlyList<OutboxDeadMessage>> ListDeadAsync(
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        if (take <= 0)
        {
            return Array.Empty<OutboxDeadMessage>();
        }

        return await db.OutboxMessages.AsNoTracking()
            .Where(message => message.Status == OutboxStatus.Dead)
            .OrderByDescending(message => message.LastModifiedOn)
            .Skip(Math.Max(0, skip))
            .Take(take)
            .Select(message => new OutboxDeadMessage(
                message.Id,
                message.MessageType,
                message.AttemptCount,
                message.CreatedOn,
                message.LastModifiedOn,
                message.LastError))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<int> RequeueDeadAsync(IReadOnlyCollection<long> messageIds, CancellationToken cancellationToken)
    {
        if (messageIds.Count == 0)
        {
            return 0;
        }

        var now = DateTimeOffset.UtcNow;
        return await db.OutboxMessages
            .Where(message => message.Status == OutboxStatus.Dead && messageIds.Contains(message.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(message => message.Status, OutboxStatus.Pending)
                .SetProperty(message => message.AttemptCount, 0)
                .SetProperty(message => message.LastError, (string?)null)
                .SetProperty(message => message.NextAttemptOn, now)
                .SetProperty(message => message.LockId, (string?)null)
                .SetProperty(message => message.UnlockedOn, (DateTimeOffset?)null)
                .SetProperty(message => message.LastModifiedOn, now), cancellationToken)
            .ConfigureAwait(false);
    }
}
