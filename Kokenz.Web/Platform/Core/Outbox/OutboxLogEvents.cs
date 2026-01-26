using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Platform.Core.Outbox;

internal static class OutboxLogEvents
{
    public static readonly EventId MessageFailed = new(11000, nameof(MessageFailed));
    public static readonly EventId MessageDeadLettered = new(11001, nameof(MessageDeadLettered));
    public static readonly EventId LockExtendFailed = new(11002, nameof(LockExtendFailed));
    public static readonly EventId LockExpired = new(11003, nameof(LockExpired));
    public static readonly EventId WorkerError = new(11004, nameof(WorkerError));
    public static readonly EventId RetentionError = new(11005, nameof(RetentionError));
}
