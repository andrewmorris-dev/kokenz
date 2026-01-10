using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainMediaAssetUploaded = Kokenz.Web.Modules.Media.Domain.Events.MediaAssetUploaded;
using SharedMediaAssetUploaded = Kokenz.Web.Shared.Media.Assets.Events.MediaAssetUploaded;

namespace Kokenz.Web.Modules.Media.App.Assets.Events;

public sealed class MediaAssetUploaded(IOutboxQueue outbox) : IEventHandler<DomainMediaAssetUploaded>
{
    public Task Handle(DomainMediaAssetUploaded domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedMediaAssetUploaded(
            domainEvent.AssetId,
            domainEvent.FileName,
            domainEvent.ContentType,
            domainEvent.SizeBytes,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
