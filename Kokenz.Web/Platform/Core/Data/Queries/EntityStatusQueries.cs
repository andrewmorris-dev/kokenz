using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Platform.Core.Data.Queries;

/// <summary>
/// Provides query helpers for filtering entities by audit status.
/// </summary>
public static class EntityStatusQueries
{
    /// <summary>
    /// Filters entities with an <see cref="AuditStatus.Active"/> status.
    /// </summary>
    public static IQueryable<IStatus> WithAnActiveStatus(this IQueryable<IStatus> query) =>
        query.WithAnActiveStatus<IStatus>();

    /// <summary>
    /// Filters entities with an <see cref="AuditStatus.Active"/> status while preserving the entity type.
    /// </summary>
    public static IQueryable<T> WithAnActiveStatus<T>(this IQueryable<T> query)
        where T : class, IStatus
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Where(x => x.AuditStatus == AuditStatus.Active);
    }

    /// <summary>
    /// Filters entities with an <see cref="AuditStatus.Inactive"/> status.
    /// </summary>
    public static IQueryable<IStatus> WithAnInactiveStatus(this IQueryable<IStatus> query) =>
        query.WithAnInactiveStatus<IStatus>();

    /// <summary>
    /// Filters entities with an <see cref="AuditStatus.Inactive"/> status while preserving the entity type.
    /// </summary>
    public static IQueryable<T> WithAnInactiveStatus<T>(this IQueryable<T> query)
        where T : class, IStatus
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Where(x => x.AuditStatus == AuditStatus.Inactive);
    }

    /// <summary>
    /// Filters entities with an <see cref="AuditStatus.Deleted"/> status.
    /// </summary>
    public static IQueryable<IStatus> WithADeletedStatus(this IQueryable<IStatus> query) =>
        query.WithADeletedStatus<IStatus>();

    /// <summary>
    /// Filters entities with an <see cref="AuditStatus.Deleted"/> status while preserving the entity type.
    /// </summary>
    public static IQueryable<T> WithADeletedStatus<T>(this IQueryable<T> query)
        where T : class, IStatus
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Where(x => x.AuditStatus == AuditStatus.Deleted);
    }
}
