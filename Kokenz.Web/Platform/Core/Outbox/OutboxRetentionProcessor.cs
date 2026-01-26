using System.Data;
using System.Diagnostics.CodeAnalysis;
using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Deletes processed and dead outbox messages based on retention rules.
/// </summary>
public sealed class OutboxRetentionProcessor
{
    private const long AdvisoryLockKey = 8732846172351;

    private readonly IKokenzDb _db;
    private readonly OutboxRetentionOptions _options;
    private readonly ILogger<OutboxRetentionProcessor> _logger;

    public OutboxRetentionProcessor(
        IKokenzDb db,
        IOptions<OutboxRetentionOptions> optionsAccessor,
        ILogger<OutboxRetentionProcessor> logger)
    {
        _db = db;
        _options = optionsAccessor?.Value ?? new OutboxRetentionOptions();
        _logger = logger;
    }

    public async Task<OutboxRetentionResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Outbox retention is disabled.");
            }
            return new OutboxRetentionResult(0, 0);
        }

        if (_options.BatchSize <= 0 || _options.MaxBatchesPerRun <= 0)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Outbox retention skipped because batch settings are invalid.");
            }
            return new OutboxRetentionResult(0, 0);
        }

        var context = (DbContext)_db;
        if (!context.Database.IsNpgsql())
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Outbox retention requires PostgreSQL.");
            }
            return new OutboxRetentionResult(0, 0);
        }

        var now = DateTimeOffset.UtcNow;
        var processedCutoff = now.AddDays(-_options.ProcessedRetentionDays);
        var deadCutoff = now.AddDays(-_options.DeadRetentionDays);
        var (qualifiedTable, _, _) = ResolveTableName(context);

        var opened = await EnsureConnectionOpenAsync(context, cancellationToken).ConfigureAwait(false);
        var lockAcquired = false;

        try
        {
            lockAcquired = await TryAcquireAdvisoryLockAsync(context, cancellationToken).ConfigureAwait(false);
            if (!lockAcquired)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Outbox retention skipped because another worker is active.");
                }
                return new OutboxRetentionResult(0, 0);
            }

            var processedDeleted = _options.ProcessedRetentionDays > 0
                ? await DeleteProcessedAsync(context, qualifiedTable, processedCutoff, cancellationToken).ConfigureAwait(false)
                : 0;
            var deadDeleted = _options.DeadRetentionDays > 0
                ? await DeleteDeadAsync(context, qualifiedTable, deadCutoff, cancellationToken).ConfigureAwait(false)
                : 0;

            return new OutboxRetentionResult(processedDeleted, deadDeleted);
        }
        finally
        {
            if (lockAcquired)
            {
                await ReleaseAdvisoryLockAsync(context, cancellationToken).ConfigureAwait(false);
            }

            if (opened)
            {
                await context.Database.CloseConnectionAsync().ConfigureAwait(false);
            }
        }
    }

    [SuppressMessage("SonarAnalyzer", "S2077", Justification = "SQL identifiers are validated against a safe allowlist.")]
    private async Task<int> DeleteProcessedAsync(
        DbContext context,
        string qualifiedTable,
        DateTimeOffset cutoff,
        CancellationToken cancellationToken)
    {
        var total = 0;

        for (var batch = 0; batch < _options.MaxBatchesPerRun; batch++)
        {
            var sql = $"""
DELETE FROM {qualifiedTable}
WHERE "Id" IN (
    SELECT "Id" FROM {qualifiedTable}
    WHERE "Status" = @p0 AND "ProcessedOn" IS NOT NULL AND "ProcessedOn" < @p1
    ORDER BY "Id"
    LIMIT @p2
)
""";

            var rows = await context.Database.ExecuteSqlRawAsync(
                sql,
                [(int)OutboxStatus.Processed, cutoff, _options.BatchSize],
                cancellationToken).ConfigureAwait(false);

            total += rows;

            if (rows < _options.BatchSize)
            {
                break;
            }
        }

        return total;
    }

    [SuppressMessage("SonarAnalyzer", "S2077", Justification = "SQL identifiers are validated against a safe allowlist.")]
    private async Task<int> DeleteDeadAsync(
        DbContext context,
        string qualifiedTable,
        DateTimeOffset cutoff,
        CancellationToken cancellationToken)
    {
        var total = 0;

        for (var batch = 0; batch < _options.MaxBatchesPerRun; batch++)
        {
            var sql = $"""
DELETE FROM {qualifiedTable}
WHERE "Id" IN (
    SELECT "Id" FROM {qualifiedTable}
    WHERE "Status" = @p0 AND "LastModifiedOn" < @p1
    ORDER BY "Id"
    LIMIT @p2
)
""";

            var rows = await context.Database.ExecuteSqlRawAsync(
                sql,
                [(int)OutboxStatus.Dead, cutoff, _options.BatchSize],
                cancellationToken).ConfigureAwait(false);

            total += rows;

            if (rows < _options.BatchSize)
            {
                break;
            }
        }

        return total;
    }

    private static async Task<bool> EnsureConnectionOpenAsync(DbContext context, CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State == ConnectionState.Open)
        {
            return false;
        }

        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static async Task<bool> TryAcquireAdvisoryLockAsync(DbContext context, CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT pg_try_advisory_lock(@p0)";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "p0";
        parameter.Value = AdvisoryLockKey;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result is bool acquired && acquired;
    }

    private async Task ReleaseAdvisoryLockAsync(DbContext context, CancellationToken cancellationToken)
    {
        try
        {
            var connection = context.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT pg_advisory_unlock(@p0)";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "p0";
            parameter.Value = AdvisoryLockKey;
            command.Parameters.Add(parameter);
            await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Failed to release outbox retention advisory lock.");
            }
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
}

public sealed record OutboxRetentionResult(int ProcessedDeleted, int DeadDeleted)
{
    public int TotalDeleted => ProcessedDeleted + DeadDeleted;
}
