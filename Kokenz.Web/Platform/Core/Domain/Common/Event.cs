using System.ComponentModel.DataAnnotations.Schema;
using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Platform.Core.Domain.Common;

/// <summary>
/// Base type for domain events captured during aggregate processing.
/// </summary>
[NotMapped]
public abstract record Event : IEvent
{
    /// <summary>
    /// Gets the unique identifier for this event instance.
    /// </summary>
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Gets a value indicating whether the event has been dispatched to external transports.
    /// </summary>
    public bool IsPublished { get; internal set; }

    /// <summary>
    /// Gets the timestamp for when the event occurred.
    /// </summary>
    public DateTimeOffset DateOccurred { get; protected set; } = DateTimeOffset.UtcNow;
}
