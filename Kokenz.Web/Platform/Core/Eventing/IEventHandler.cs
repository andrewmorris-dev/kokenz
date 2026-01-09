using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Handles a specific event type within the Kokenz event pipeline.
/// </summary>
/// <typeparam name="TEvent">The event type to handle.</typeparam>
public interface IEventHandler<in TEvent> where TEvent : IEvent
{
    /// <summary>
    /// Processes the supplied event.
    /// </summary>
    /// <param name="domainEvent">The event instance to handle.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}
