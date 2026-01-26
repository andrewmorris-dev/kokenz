using Kokenz.Web.Platform.Core.Data.Entities;

namespace Kokenz.Web.Platform.Core.Outbox;

public interface IOutboxAdmin
{
    Task<IReadOnlyList<OutboxDeadMessage>> ListDeadAsync(int skip, int take, CancellationToken cancellationToken);
    Task<int> RequeueDeadAsync(IReadOnlyCollection<long> messageIds, CancellationToken cancellationToken);
}
