using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Dispatches events to their corresponding handlers.
/// </summary>
public interface IEventDispatcher
{
    /// <summary>
    /// Dispatches the provided events to all registered handlers.
    /// </summary>
    /// <param name="events">The events to dispatch.</param>
    /// <param name="cancellationToken">Token used to cancel dispatching.</param>
    Task Dispatch(IEnumerable<IEvent> events, CancellationToken cancellationToken = default);
}
