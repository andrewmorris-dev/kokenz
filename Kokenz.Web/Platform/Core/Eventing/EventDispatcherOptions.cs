namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Configuration options for event dispatching.
/// </summary>
public sealed class EventDispatcherOptions
{
    public bool ContinueOnHandlerErrorForOutboxEvents { get; init; }
}
