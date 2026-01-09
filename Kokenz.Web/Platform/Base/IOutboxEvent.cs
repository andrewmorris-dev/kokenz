namespace Kokenz.Web.Platform.Base;

/// <summary>
/// Marker interface for events that should be persisted to the outbox.
/// </summary>
public interface IOutboxEvent : IEvent
{
}
