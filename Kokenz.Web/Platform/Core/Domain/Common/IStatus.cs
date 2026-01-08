using Kokenz.Web.Platform.Core.Data;

namespace Kokenz.Web.Platform.Core.Domain.Common;

/// <summary>
///     Interface representation of an entity's status.
/// </summary>
public interface IStatus
{
    /// <summary>
    ///     Gets or sets the current status of the entity.
    /// </summary>
    public AuditStatus AuditStatus { get; }
}