using System.Linq.Expressions;
using System.Reflection;
using Kokenz.Web.Platform.Core.Data.Configs;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Platform.Core.Domain.Exceptions;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Platform.Core.Data;

public abstract class KokenzDb<TUser, TRole>(DbContextOptions options, IHandlerContextAccessor accessor)
    : IdentityDbContext<TUser, TRole, Guid>(options), IKokenzDb
    where TUser : IdentityUser<Guid>
    where TRole : IdentityRole<Guid>
{
    /// <summary>
    /// Exposes the database facade for provider-specific operations.
    /// </summary>
    public new DatabaseFacade Database => base.Database;

    /// <summary>
    /// Applies Kokenz conventions in addition to consumer-provided model configuration.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IKokenzDb).Assembly);

        // Apply global query filter for soft-deletable entities so only active records are returned
        // TODO: Make overrides so that inactive and deleted records can be queried when needed
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            // skip owned types; only root entities need the audit-state filter
            if (entity.IsOwned())
            {
                continue;
            }

            var clrType = entity.ClrType;
            if (!clrType.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEntityWithAuditAndStatus<>)))
            {
                continue;
            }

            if (entity.GetDeclaredQueryFilters().Count > 0)
            {
                continue; // existing filter should win
            }

            var parameter = Expression.Parameter(clrType, "entity");
            var deletedOn = Expression.Equal(
                Expression.Property(parameter, nameof(IEntityWithAuditAndStatus<Guid>.DeletedOn)),
                Expression.Constant(null, typeof(DateTimeOffset?)));
            var inactivatedOn = Expression.Equal(
                Expression.Property(parameter, nameof(IEntityWithAuditAndStatus<Guid>.InactivatedOn)),
                Expression.Constant(null, typeof(DateTimeOffset?)));
            var body = Expression.AndAlso(deletedOn, inactivatedOn);

            entity.SetQueryFilter(Expression.Lambda(body, parameter));
        }

        KokenzOnModelCreating(modelBuilder);

        if (Database.IsNpgsql())
        {
            ApplyApplicationRowVersioning(modelBuilder);
        }
        modelBuilder.IgnoreDomainEvents();
    }

    /// <summary>
    /// Allows derived contexts to extend model configuration.
    /// </summary>
    /// <param name="builder">The model builder supplied by EF Core.</param>
    protected abstract void KokenzOnModelCreating(ModelBuilder builder);

    /// <summary>
    /// Applies Kokenz defaults followed by consumer configuration hooks.
    /// </summary>
    /// <param name="optionsBuilder">The options builder used to configure the context.</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        KokenzOnConfiguring(optionsBuilder);
    }

    /// <summary>
    /// Allows derived contexts to customise provider-specific options.
    /// </summary>
    /// <param name="optionsBuilder">The options builder supplied by EF Core.</param>
    protected abstract void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder);

    /// <summary>
    /// Persists changes to the database while executing auditing and outbox processing.
    /// </summary>
    public override int SaveChanges() => SaveChangesAsync().ConfigureAwait(false).GetAwaiter().GetResult();

    /// <summary>
    /// Persists changes to the database while executing auditing and outbox processing.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the save operation.</param>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new())
    {
        var auditContext = CreateAuditContext();
        var auditEntries = CollectAuditEntries(auditContext);

        AppendAuditLogs(auditContext, auditEntries);
        var domainEventEntries = CollectDomainEventEntries();
        var domainEvents = CollectDomainEvents(domainEventEntries);

        if (domainEvents.Count > 0)
        {
            var dispatcher = this.GetService<IEventDispatcher>();
            if (dispatcher is null)
            {
                var loggerFactory = this.GetService<ILoggerFactory>();
                var logger = loggerFactory?.CreateLogger(GetType());
                if (logger?.IsEnabled(LogLevel.Warning) == true)
                {
                    logger.LogWarning("No IEventDispatcher is registered. Domain events will not be dispatched.");
                }
            }
            else
            {
                await dispatcher.Dispatch(domainEvents, cancellationToken).ConfigureAwait(false);
            }
        }

        int result;
        try
        {
            result = await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException();
        }

        if (domainEventEntries.Count > 0)
        {
            domainEventEntries.ForEach(e => e.Entity.ClearEvents());
        }

        return result;
    }

    private AuditContext CreateAuditContext()
    {
        var now = DateTimeOffset.UtcNow;
        var correlationId = Guid.TryParse(accessor?.Current?.CorrelationId, out var parsedCorrelationId)
            ? parsedCorrelationId
            : Guid.Empty;

        return new AuditContext(now, accessor?.Current?.UserId, correlationId);
    }

    private List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry> CollectAuditEntries(AuditContext context)
    {
        var auditEntries = new List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry>();
        var auditEntitiesCache = new Dictionary<Type, bool>();
        var propertiesCache = new Dictionary<Type, (PropertyInfo? CreatedBy, PropertyInfo? CreatedOn, PropertyInfo? ModifiedBy, PropertyInfo? ModifiedOn)>();

        foreach (var entry in ChangeTracker.Entries())
        {
            var entityType = entry.Entity.GetType();
            if (!IsAuditable(entityType, auditEntitiesCache))
            {
                continue;
            }

            var props = GetAuditProperties(entityType, propertiesCache);
            ApplyAuditState(entry, props, context, auditEntries);
        }

        return auditEntries;
    }

    private static bool IsAuditable(Type entityType, Dictionary<Type, bool> cache)
    {
        if (cache.TryGetValue(entityType, out var entityIsAuditable))
        {
            return entityIsAuditable;
        }

        entityIsAuditable = entityType.GetInterfaces()
            .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEntityWithAudit<>));
        cache[entityType] = entityIsAuditable;

        return entityIsAuditable;
    }

    private static (PropertyInfo? CreatedBy, PropertyInfo? CreatedOn, PropertyInfo? ModifiedBy, PropertyInfo? ModifiedOn) GetAuditProperties(
        Type entityType,
        Dictionary<Type, (PropertyInfo? CreatedBy, PropertyInfo? CreatedOn, PropertyInfo? ModifiedBy, PropertyInfo? ModifiedOn)> cache)
    {
        if (!cache.TryGetValue(entityType, out var props))
        {
            props = (
                CreatedBy: entityType.GetProperty(nameof(IAudit.CreatedBy)),
                CreatedOn: entityType.GetProperty(nameof(IAudit.CreatedOn)),
                ModifiedBy: entityType.GetProperty(nameof(IAudit.LastModifiedBy)),
                ModifiedOn: entityType.GetProperty(nameof(IAudit.LastModifiedOn))
            );
            cache[entityType] = props;
        }

        return props;
    }

    private static void ApplyAuditState(
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry,
        (PropertyInfo? CreatedBy, PropertyInfo? CreatedOn, PropertyInfo? ModifiedBy, PropertyInfo? ModifiedOn) props,
        AuditContext context,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry> auditEntries)
    {
        switch (entry.State)
        {
            case EntityState.Added:
                SetAuditUser(props.CreatedBy, entry.Entity, context.UserId, preserveExisting: true);
                props.CreatedOn?.SetValue(entry.Entity, context.Now);
                StampRowVersion(entry);
                auditEntries.Add(entry);
                break;
            case EntityState.Modified:
                SetAuditUser(props.ModifiedBy, entry.Entity, context.UserId, preserveExisting: false);
                props.ModifiedOn?.SetValue(entry.Entity, context.Now);
                StampRowVersion(entry);
                auditEntries.Add(entry);
                break;
            case EntityState.Deleted:
                if (TrySoftDelete(entry, props, context.UserId, context.Now))
                {
                    entry.State = EntityState.Modified;
                    auditEntries.Add(entry);
                }
                break;
        }
    }

    private static void SetAuditUser(PropertyInfo? property, object entity, string? userId, bool preserveExisting)
    {
        if (property is null)
        {
            return;
        }

        var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        var isGuid = targetType == typeof(Guid);

        if (preserveExisting)
        {
            var current = property.GetValue(entity);
            if (current is not null)
            {
                if (!(isGuid && current is Guid guid && guid == Guid.Empty))
                {
                    return;
                }
            }
        }

        if (isGuid)
        {
            var value = Guid.TryParse(userId, out var parsed) ? parsed : Guid.Empty;
            property.SetValue(entity, value);
            return;
        }

        if (targetType == typeof(string))
        {
            property.SetValue(entity, userId);
            return;
        }

        property.SetValue(entity, userId);
    }

    private void AppendAuditLogs(
        AuditContext context,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry> auditEntries)
    {
        foreach (var entry in auditEntries)
        {
            var audit = new AuditLog
            {
                CorrelationId = context.CorrelationId,
                Entity = entry.Entity.GetType().Name,
                State = entry.State.ToString(),
                CreatedBy = Guid.TryParse(context.UserId, out var userId) ? userId : Guid.Empty,
                CreatedOn = context.Now,
                Items = new List<AuditLogItem>()
            };

            foreach (var prop in entry.Properties)
            {
                if (entry.State == EntityState.Modified && !prop.IsModified)
                {
                    continue;
                }

                var oldVal = entry.State == EntityState.Modified ? prop.OriginalValue?.ToString() : null;
                var newVal = prop.CurrentValue?.ToString();
                oldVal = TrimToLength(oldVal, AuditLogItemConfig.Rules.ValueMaxLength);
                newVal = TrimToLength(newVal, AuditLogItemConfig.Rules.ValueMaxLength);
                audit.Items.Add(new AuditLogItem
                {
                    Property = prop.Metadata.Name,
                    OldValue = oldVal,
                    NewValue = newVal
                });
            }

            AuditLogs.Add(audit);
        }
    }

    private List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<IHasDomainEvents>> CollectDomainEventEntries()
    {
        return ChangeTracker
            .Entries<IHasDomainEvents>()
            .Where(e => e.Entity.Events.Count > 0)
            .ToList();
    }

    private static List<Kokenz.Web.Platform.Base.IEvent> CollectDomainEvents(
        IEnumerable<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<IHasDomainEvents>> domainEventEntries)
    {
        return domainEventEntries
            .SelectMany(e => e.Entity.Events)
            .Cast<Kokenz.Web.Platform.Base.IEvent>()
            .ToList();
    }

    private sealed record AuditContext(DateTimeOffset Now, string? UserId, Guid CorrelationId);

    private static void ApplyApplicationRowVersioning(ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            var rowVersionProperty = entity.FindProperty(nameof(EntityWithAuditAndStatus<Guid>.RowVersion));
            if (rowVersionProperty is null)
            {
                continue;
            }

            modelBuilder.Entity(entity.ClrType)
                .Property(nameof(EntityWithAuditAndStatus<Guid>.RowVersion))
                .IsConcurrencyToken()
                .ValueGeneratedNever();
        }
    }

    private static void StampRowVersion(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry)
    {
        var rowVersionProperty = entry.Metadata.FindProperty(nameof(EntityWithAuditAndStatus<Guid>.RowVersion));
        if (rowVersionProperty?.ClrType != typeof(byte[]))
        {
            return;
        }

        entry.Property(rowVersionProperty.Name).CurrentValue = Guid.NewGuid().ToByteArray();
        entry.Property(rowVersionProperty.Name).IsModified = true;
    }

    private static string? TrimToLength(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value.Substring(0, maxLength);
    }

    private static bool TrySoftDelete(
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry,
        (PropertyInfo? CreatedBy, PropertyInfo? CreatedOn, PropertyInfo? ModifiedBy, PropertyInfo? ModifiedOn) props,
        string? userId,
        DateTimeOffset deletedOn)
    {
        var entityType = entry.Entity.GetType();
        var supportsSoftDelete = entityType.GetInterfaces()
            .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEntityWithAuditAndStatus<>));

        if (!supportsSoftDelete)
        {
            return false;
        }

        var deletedOnProp = entityType.GetProperty(nameof(EntityWithAuditAndStatus<Guid>.DeletedOn));
        var deletedByProp = entityType.GetProperty(nameof(EntityWithAuditAndStatus<Guid>.DeletedBy));

        deletedOnProp?.SetValue(entry.Entity, deletedOn);
        if (deletedByProp is not null)
        {
            if (Guid.TryParse(userId, out var parsedUserId))
            {
                deletedByProp.SetValue(entry.Entity, parsedUserId);
            }
            else
            {
                deletedByProp.SetValue(entry.Entity, null);
            }
        }

        const string deletedOnPropertyName = nameof(EntityWithAuditAndStatus<Guid>.DeletedOn);
        if (entry.Metadata.FindProperty(deletedOnPropertyName) is not null)
        {
            entry.Property(deletedOnPropertyName).IsModified = true;
        }

        const string deletedByPropertyName = nameof(EntityWithAuditAndStatus<Guid>.DeletedBy);
        if (entry.Metadata.FindProperty(deletedByPropertyName) is not null)
        {
            entry.Property(deletedByPropertyName).IsModified = true;
        }

        props.ModifiedOn?.SetValue(entry.Entity, deletedOn);
        if (props.ModifiedBy is not null)
        {
            if (Guid.TryParse(userId, out var parsedUserId))
            {
                props.ModifiedBy.SetValue(entry.Entity, parsedUserId);
            }
            else
            {
                props.ModifiedBy.SetValue(entry.Entity, null);
            }
        }

        return true;
    }

    /// <summary>
    /// Gets the audit log set.
    /// </summary>
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    /// <summary>
    /// Gets the audit log item set.
    /// </summary>
    public DbSet<AuditLogItem> AuditLogItems { get; set; } = null!;

    /// <summary>
    /// Gets the generic attribute set.
    /// </summary>
    public DbSet<GenericAttribute> GenericAttributes => Set<GenericAttribute>();

    /// <summary>
    /// Gets the seeder log set.
    /// </summary>
    public DbSet<SeederLog> SeederLogs => Set<SeederLog>();

    /// <summary>
    /// Gets the outbox message set.
    /// </summary>
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
}
