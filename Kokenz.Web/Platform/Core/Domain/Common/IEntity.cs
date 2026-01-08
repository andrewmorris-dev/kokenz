namespace Kokenz.Web.Platform.Core.Domain.Common;

/// <summary>
///     Interface representation of an entity. All entities should implement this.
/// </summary>
/// <typeparam name="T">The type that will represent the entity's ID field.</typeparam>
public interface IEntity<T>
{
    /// <summary>
    ///     Gets or sets the ID of the entity.
    /// </summary>
    T Id { get; set; }
}