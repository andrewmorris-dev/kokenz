using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Profiles.Sync;

public interface IProfileSyncOrchestrator
{
    Task<bool> TriggerSyncAsync(CancellationToken cancellationToken = default);
}
