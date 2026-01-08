using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Platform.Core.Domain.Events;

/// <summary>
/// Event raised when a generic attribute is removed from an entity.
/// </summary>
/// <param name="Entity">The entity that owned the attribute.</param>
/// <param name="Key">The key that was removed.</param>
public record GenericAttributeRemovedEvent(object Entity, string Key) : Event;
