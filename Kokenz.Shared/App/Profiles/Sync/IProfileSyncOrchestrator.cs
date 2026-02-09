namespace Kokenz.Shared.App.Profiles.Sync;

public interface IProfileSyncOrchestrator
{
    Task<bool> TriggerSyncAsync(CancellationToken cancellationToken = default);
}
