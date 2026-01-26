namespace Kokenz.Web.Platform.Core.Outbox;

public sealed record OutboxDeadMessage(
    long Id,
    string MessageType,
    int AttemptCount,
    DateTimeOffset CreatedOn,
    DateTimeOffset LastModifiedOn,
    string? LastError);
