namespace Kokenz.Web.Platform.Base;

/// <summary>
/// Represents an event that carries a request identifier for idempotency tracking.
/// </summary>
public interface IEventWithRequestId
{
    Guid RequestId { get; }
}
