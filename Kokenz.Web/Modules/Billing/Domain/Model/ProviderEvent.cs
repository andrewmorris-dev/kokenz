using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Stores a raw payment-provider webhook event for idempotent processing and auditing.
/// </summary>
/// <remarks>
/// Webhook receivers persist provider events so multiple workers can safely process the same incoming callback
/// without double-applying side effects. The <see cref="Status"/> field is used to claim and track processing.
/// </remarks>
public sealed class ProviderEvent : EntityWithAudit<Guid>
{
    public PaymentProvider Provider { get; private set; }
    public string ProviderEventId { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty;
    public ProviderEventStatus Status { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public string? Signature { get; private set; }
    public DateTimeOffset ReceivedOn { get; private set; }
    public DateTimeOffset? ProcessedOn { get; private set; }
    public string? Error { get; private set; }

    /// <summary>
    /// Creates a new provider event in the <see cref="ProviderEventStatus.Received"/> state.
    /// </summary>
    public static ProviderEvent Receive(
        PaymentProvider provider,
        string providerEventId,
        string eventType,
        string payload,
        string? signature,
        DateTimeOffset receivedOn)
    {
        if (provider == PaymentProvider.None)
        {
            throw new ArgumentException("Provider is required.", nameof(provider));
        }

        if (string.IsNullOrWhiteSpace(providerEventId))
        {
            throw new ArgumentException("Provider event id is required.", nameof(providerEventId));
        }

        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentException("Event type is required.", nameof(eventType));
        }

        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("Payload is required.", nameof(payload));
        }

        var trimmedEventId = providerEventId.Trim();
        if (trimmedEventId.Length > Rules.ProviderEventIdMaxLength)
        {
            throw new ArgumentException(
                $"Provider event id cannot exceed {Rules.ProviderEventIdMaxLength} characters.",
                nameof(providerEventId));
        }

        var trimmedEventType = eventType.Trim();
        if (trimmedEventType.Length > Rules.EventTypeMaxLength)
        {
            throw new ArgumentException(
                $"Event type cannot exceed {Rules.EventTypeMaxLength} characters.",
                nameof(eventType));
        }

        if (signature is not null && signature.Length > Rules.SignatureMaxLength)
        {
            throw new ArgumentException(
                $"Signature cannot exceed {Rules.SignatureMaxLength} characters.",
                nameof(signature));
        }

        if (receivedOn == default)
        {
            throw new ArgumentException("ReceivedOn must be a valid timestamp.", nameof(receivedOn));
        }

        return new ProviderEvent
        {
            Id = Guid.CreateVersion7(),
            Provider = provider,
            ProviderEventId = trimmedEventId,
            EventType = trimmedEventType,
            Payload = payload,
            Signature = signature,
            Status = ProviderEventStatus.Received,
            ReceivedOn = receivedOn
        };
    }

    /// <summary>
    /// Marks the event as processing (typically after it has been claimed by a worker).
    /// </summary>
    public void MarkProcessing()
    {
        Status = ProviderEventStatus.Processing;
        Error = null;
    }

    /// <summary>
    /// Marks the event as processed successfully.
    /// </summary>
    public void MarkProcessed(DateTimeOffset processedOn)
    {
        if (processedOn == default)
        {
            throw new ArgumentException("ProcessedOn must be a valid timestamp.", nameof(processedOn));
        }

        Status = ProviderEventStatus.Processed;
        ProcessedOn = processedOn;
        Error = null;
    }

    /// <summary>
    /// Marks the event as ignored and stores an optional reason.
    /// </summary>
    public void MarkIgnored(DateTimeOffset processedOn, string? reason)
    {
        if (processedOn == default)
        {
            throw new ArgumentException("ProcessedOn must be a valid timestamp.", nameof(processedOn));
        }

        Status = ProviderEventStatus.Ignored;
        ProcessedOn = processedOn;
        Error = TrimError(reason);
    }

    /// <summary>
    /// Marks the event as failed and stores an error message.
    /// </summary>
    public void MarkFailed(DateTimeOffset processedOn, string error)
    {
        if (processedOn == default)
        {
            throw new ArgumentException("ProcessedOn must be a valid timestamp.", nameof(processedOn));
        }

        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("Error is required.", nameof(error));
        }

        Status = ProviderEventStatus.Failed;
        ProcessedOn = processedOn;
        Error = TrimError(error);
    }

    private static string? TrimError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return null;
        }

        var trimmed = error.Trim();
        if (trimmed.Length <= Rules.ErrorMaxLength)
        {
            return trimmed;
        }

        return trimmed[..Rules.ErrorMaxLength];
    }

    /// <summary>
    /// Validation limits for provider event fields.
    /// </summary>
    public static class Rules
    {
        public const int ProviderEventIdMaxLength = 128;
        public const int EventTypeMaxLength = 200;
        public const int SignatureMaxLength = 512;
        public const int ErrorMaxLength = 1024;
    }
}
