using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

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

    public void MarkProcessing()
    {
        Status = ProviderEventStatus.Processing;
        Error = null;
    }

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

    public static class Rules
    {
        public const int ProviderEventIdMaxLength = 128;
        public const int EventTypeMaxLength = 200;
        public const int SignatureMaxLength = 512;
        public const int ErrorMaxLength = 1024;
    }
}
