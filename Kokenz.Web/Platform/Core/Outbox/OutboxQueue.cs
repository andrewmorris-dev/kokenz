using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Default outbox queue implementation backed by the application database.
/// </summary>
public sealed class OutboxQueue(
    IKokenzDb db,
    IHandlerContextAccessor accessor,
    ILogger<OutboxQueue> logger,
    IOptions<OutboxEventRegistryOptions>? registryOptionsAccessor = null) : IOutboxQueue
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly OutboxEventRegistryOptions _registryOptions = registryOptionsAccessor?.Value ?? new OutboxEventRegistryOptions();

    public void Enqueue(IOutboxEvent @event, string? dedupKey = null, IReadOnlyDictionary<string, string>? headers = null)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var eventType = @event.GetType();
        if (_registryOptions.ShouldEnforce(eventType.Assembly) &&
            eventType.GetCustomAttribute<OutboxEventAttribute>() is null)
        {
            throw new InvalidOperationException($"Outbox event '{eventType.FullName ?? eventType.Name}' must declare [{nameof(OutboxEventAttribute)}].");
        }
        var payload = JsonSerializer.Serialize(@event, eventType, JsonOptions);
        var headerJson = headers is null || headers.Count == 0
            ? null
            : JsonSerializer.Serialize(headers, JsonOptions);
        var correlationId = accessor.Current?.CorrelationId;

        if (!string.IsNullOrWhiteSpace(dedupKey) &&
            db.OutboxMessages.Local.Any(message => message.DedupKey == dedupKey))
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Outbox message with dedup key {DedupKey} is already tracked.", dedupKey);
            }
            return;
        }

        var message = OutboxMessage.Create(
            messageType: OutboxEventName.Resolve(eventType),
            payloadJson: payload,
            headersJson: headerJson,
            correlationId: correlationId,
            dedupKey: dedupKey);

        db.OutboxMessages.Add(message);
    }

    public Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
        int batchSize,
        TimeSpan lockDuration,
        CancellationToken cancellationToken) =>
        ClaimBatchAsync(batchSize, lockDuration, messageTypes: null, cancellationToken);

    [SuppressMessage("SonarAnalyzer", "S2077", Justification = "SQL identifiers are validated against a safe allowlist.")]
    public async Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
        int batchSize,
        TimeSpan lockDuration,
        IReadOnlyCollection<string>? messageTypes,
        CancellationToken cancellationToken)
    {
        if (batchSize <= 0)
        {
            return Array.Empty<OutboxMessage>();
        }

        var context = (DbContext)db;
        var (qualifiedTable, _, _) = ResolveTableName(context);
        var now = DateTimeOffset.UtcNow;
        var lockId = Guid.NewGuid().ToString("N");
        var unlockedOn = now.Add(lockDuration);
        var normalizedTypes = NormalizeMessageTypes(messageTypes);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var parameters = new List<object>
        {
            (int)OutboxStatus.Pending,
            now,
            (int)OutboxStatus.Processing,
            batchSize
        };

        var filterClause = string.Empty;
        if (normalizedTypes is { Length: > 0 })
        {
            var placeholders = new string[normalizedTypes.Length];
            for (var i = 0; i < normalizedTypes.Length; i++)
            {
                placeholders[i] = $"@p{parameters.Count}";
                parameters.Add(normalizedTypes[i]);
            }
            filterClause = $" AND \"MessageType\" IN ({string.Join(", ", placeholders)})";
        }

        var sql = $"""
SELECT * FROM {qualifiedTable}
WHERE (
    ("Status" = @p0 AND "NextAttemptOn" <= @p1 AND ("UnlockedOn" IS NULL OR "UnlockedOn" < @p1))
    OR ("Status" = @p2 AND "UnlockedOn" < @p1)
){filterClause}
ORDER BY "Id"
LIMIT @p3
FOR UPDATE SKIP LOCKED
""";

        var batch = await context.Set<OutboxMessage>()
            .FromSqlRaw(sql, parameters.ToArray())
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var message in batch)
        {
            message.MarkProcessing(lockId, unlockedOn);
        }

        if (batch.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return batch;
    }

    public async Task MarkProcessedAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var context = (DbContext)db;
        var rows = await context.Set<OutboxMessage>()
            .Where(x => x.Id == message.Id && x.LockId == message.LockId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, OutboxStatus.Processed)
                .SetProperty(x => x.ProcessedOn, DateTimeOffset.UtcNow)
                .SetProperty(x => x.LockId, (string?)null)
                .SetProperty(x => x.UnlockedOn, (DateTimeOffset?)null)
                .SetProperty(x => x.LastModifiedOn, DateTimeOffset.UtcNow), cancellationToken)
            .ConfigureAwait(false);

        if (rows == 0 && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(
                OutboxLogEvents.LockExpired,
                "Outbox message {MessageId} was not updated because the lock expired.",
                message.Id);
        }
    }

    public async Task<bool> ExtendLockAsync(OutboxMessage message, DateTimeOffset unlockedOn, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var context = (DbContext)db;
        var rows = await context.Set<OutboxMessage>()
            .Where(x => x.Id == message.Id && x.LockId == message.LockId && x.Status == OutboxStatus.Processing)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.UnlockedOn, unlockedOn)
                .SetProperty(x => x.LastModifiedOn, DateTimeOffset.UtcNow), cancellationToken)
            .ConfigureAwait(false);

        if (rows == 0 && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(
                OutboxLogEvents.LockExtendFailed,
                "Outbox message {MessageId} lock was not extended because the lock expired.",
                message.Id);
        }

        return rows > 0;
    }

    public async Task MarkFailedAsync(OutboxMessage message, Exception exception, DateTimeOffset nextAttemptOn, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(exception);

        var context = (DbContext)db;
        var rows = await context.Set<OutboxMessage>()
            .Where(x => x.Id == message.Id && x.LockId == message.LockId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, OutboxStatus.Pending)
                .SetProperty(x => x.LastError, exception.ToString())
                .SetProperty(x => x.NextAttemptOn, nextAttemptOn)
                .SetProperty(x => x.LockId, (string?)null)
                .SetProperty(x => x.UnlockedOn, (DateTimeOffset?)null)
                .SetProperty(x => x.LastModifiedOn, DateTimeOffset.UtcNow), cancellationToken)
            .ConfigureAwait(false);

        if (rows == 0 && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(
                OutboxLogEvents.LockExpired,
                "Outbox message {MessageId} failure was not recorded because the lock expired.",
                message.Id);
        }
    }

    public async Task MarkDeadAsync(OutboxMessage message, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(exception);

        var context = (DbContext)db;
        var rows = await context.Set<OutboxMessage>()
            .Where(x => x.Id == message.Id && x.LockId == message.LockId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, OutboxStatus.Dead)
                .SetProperty(x => x.LastError, exception.ToString())
                .SetProperty(x => x.LockId, (string?)null)
                .SetProperty(x => x.UnlockedOn, (DateTimeOffset?)null)
                .SetProperty(x => x.LastModifiedOn, DateTimeOffset.UtcNow), cancellationToken)
            .ConfigureAwait(false);

        if (rows == 0 && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(
                OutboxLogEvents.LockExpired,
                "Outbox message {MessageId} dead-letter was not recorded because the lock expired.",
                message.Id);
        }
    }

    private static (string QualifiedTable, string? Schema, string Table) ResolveTableName(DbContext context)
    {
        var entityType = context.Model.FindEntityType(typeof(OutboxMessage))
                        ?? throw new InvalidOperationException("OutboxMessage entity type is not mapped.");
        var table = entityType.GetTableName() ?? "OutboxMessages";
        var schema = entityType.GetSchema();
        ValidateIdentifier(table, "table");
        ValidateIdentifier(schema, "schema");
        var qualified = schema is null
            ? $"\"{table}\""
            : $"\"{schema}\".\"{table}\"";
        return (qualified, schema, table);
    }

    private static void ValidateIdentifier(string? identifier, string kind)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return;
        }

        if (!IsSafeIdentifier(identifier))
        {
            throw new InvalidOperationException($"Outbox {kind} name '{identifier}' is not a valid SQL identifier.");
        }
    }

    private static bool IsSafeIdentifier(string identifier)
    {
        if (identifier.Length == 0)
        {
            return false;
        }

        if (!IsIdentifierStart(identifier[0]))
        {
            return false;
        }

        for (var i = 1; i < identifier.Length; i++)
        {
            if (!IsIdentifierPart(identifier[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsIdentifierStart(char value) =>
        (value >= 'A' && value <= 'Z') ||
        (value >= 'a' && value <= 'z') ||
        value == '_';

    private static bool IsIdentifierPart(char value) =>
        IsIdentifierStart(value) || (value >= '0' && value <= '9');

    private static string[]? NormalizeMessageTypes(IReadOnlyCollection<string>? messageTypes)
    {
        if (messageTypes is null || messageTypes.Count == 0)
        {
            return null;
        }

        var unique = new HashSet<string>(StringComparer.Ordinal);
        foreach (var messageType in messageTypes)
        {
            if (string.IsNullOrWhiteSpace(messageType))
            {
                continue;
            }

            var trimmed = messageType.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            unique.Add(trimmed);
        }

        return unique.Count == 0 ? null : unique.ToArray();
    }
}
