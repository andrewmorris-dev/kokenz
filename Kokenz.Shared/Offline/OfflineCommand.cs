using System;

namespace Kokenz.Shared.Offline;

public enum OfflineCommandStatus
{
    Pending = 0,
    InFlight = 1,
    Succeeded = 2,
    Failed = 3,
    Conflict = 4
}

public sealed record OfflineCommand(
    Guid Id,
    string Type,
    string Payload,
    DateTimeOffset CreatedOn,
    OfflineCommandStatus Status,
    int AttemptCount,
    DateTimeOffset? LastAttemptOn,
    string? LastError);
