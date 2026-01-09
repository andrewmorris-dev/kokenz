using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Kokenz.Web.Platform.Core.Data;

/// <summary>
/// Abstraction over the Kokenz relational database context.
/// </summary>
public interface IKokenzDb : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Gets the EF Core database facade for executing commands and migrations.
    /// </summary>
    DatabaseFacade Database { get; }

    /// <summary>
    /// Persists pending changes to the database.
    /// </summary>
    int SaveChanges();

    /// <summary>
    /// Persists pending changes to the database asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Gets the audit log set.
    /// </summary>
    DbSet<AuditLog> AuditLogs { get; }

    /// <summary>
    /// Gets the audit log item set.
    /// </summary>
    DbSet<AuditLogItem> AuditLogItems { get; }

    /// <summary>
    /// Gets the generic attribute set.
    /// </summary>
    DbSet<GenericAttribute> GenericAttributes { get; }

    /// <summary>
    /// Gets the seeder audit set.
    /// </summary>
    DbSet<SeederLog> SeederLogs { get; }

    /// <summary>
    /// Gets the outbox message set.
    /// </summary>
    DbSet<OutboxMessage> OutboxMessages { get; }
}

