using Kokenz.Web.Modules.Media.Data;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedGoalImageAttached = Kokenz.Web.Shared.Planning.Goals.Events.GoalImageAttached;

namespace Kokenz.Web.Modules.Media.App.Assets.Events;

public sealed class GoalImageAttached(IModuleDb db, ILogger<GoalImageAttached> logger) : IEventHandler<SharedGoalImageAttached>
{
    public async Task Handle(SharedGoalImageAttached @event, CancellationToken cancellationToken)
    {
        var asset = await db.MediaAssets
            .SingleOrDefaultAsync(candidate => candidate.Id == @event.AssetId, cancellationToken);

        if (asset is null)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Media asset {AssetId} not found while marking attachment.", @event.AssetId);
            }
            return;
        }

        if (asset.AttachedOn is null || asset.AttachedOn != @event.OccurredOn)
        {
            asset.MarkAttached(@event.OccurredOn);
        }

        if (@event.PreviousAssetId.HasValue)
        {
            var previous = await db.MediaAssets
                .SingleOrDefaultAsync(candidate => candidate.Id == @event.PreviousAssetId.Value, cancellationToken);
            previous?.ClearAttachment();
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
