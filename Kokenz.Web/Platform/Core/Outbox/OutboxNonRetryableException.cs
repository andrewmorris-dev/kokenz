namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Represents a failure that should not be retried by the outbox processor.
/// </summary>
public sealed class OutboxNonRetryableException : Exception
{
    public OutboxNonRetryableException(string message)
        : base(message)
    {
    }

    public OutboxNonRetryableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
