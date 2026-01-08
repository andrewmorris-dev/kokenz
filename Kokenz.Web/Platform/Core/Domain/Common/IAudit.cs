namespace Kokenz.Web.Platform.Core.Domain.Common;

/// <summary>
/// Describes audit metadata captured on entities.
/// </summary>
public interface IAudit : ICreated
{
    /// <summary>
    /// Gets the identifier of the user that last updated the entity.
    /// </summary>
    Guid LastModifiedBy { get; }

    /// <summary>
    /// Gets when the entity was last updated.
    /// </summary>
    DateTimeOffset LastModifiedOn { get; }
}
