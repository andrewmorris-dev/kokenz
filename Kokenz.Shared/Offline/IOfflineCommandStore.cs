using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Offline;

public interface IOfflineCommandStore
{
    Task EnqueueAsync(OfflineCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OfflineCommand>> GetPendingAsync(int maxBatch, CancellationToken cancellationToken = default);
    Task UpdateAsync(OfflineCommand command, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid commandId, CancellationToken cancellationToken = default);
}
