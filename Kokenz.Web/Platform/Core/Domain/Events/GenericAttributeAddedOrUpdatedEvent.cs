using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Platform.Core.Domain.Events;

/// <summary>
/// Event raised when a generic attribute is added or updated on an entity.
/// </summary>
/// <param name="Entity">The entity that owns the attribute.</param>
/// <param name="Key">The attribute key.</param>
/// <param name="Value">The new attribute value.</param>
public record GenericAttributeAddedOrUpdatedEvent(object Entity, string Key, object Value) : Event;
