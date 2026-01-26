using Kokenz.Web.Modules.Messaging.Storage;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Messaging.Domain.Model;

public sealed class MessagingMessage : EntityWithAudit<Guid>
{
    public string Channel { get; private set; } = string.Empty;
    public string MessageType { get; private set; } = string.Empty;
    public string TemplateKey { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;

    public string RecipientEmailAddress { get; private set; } = string.Empty;
    public string? RecipientName { get; private set; }

    public string SenderEmailAddress { get; private set; } = string.Empty;
    public string? SenderName { get; private set; }

    public string? ReplyToEmailAddress { get; private set; }
    public string? ReplyToName { get; private set; }

    public string ProviderName { get; private set; } = string.Empty;
    public string? ProviderMessageIdentifier { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }

    public MessagingDeliveryStatus Status { get; private set; } = MessagingDeliveryStatus.Pending;
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }

    public string BodyBlobPath { get; private set; } = string.Empty;
    public string BodyContentType { get; private set; } = "text/html";
    public long BodySizeBytes { get; private set; }
    public string BodyChecksum { get; private set; } = string.Empty;

    public string PayloadJson { get; private set; } = string.Empty;
    public string MetadataJson { get; private set; } = string.Empty;
    public string BodyPreview { get; private set; } = string.Empty;

    public static MessagingMessage CreatePending(
        Guid requestId,
        string channel,
        string messageType,
        string templateKey,
        string subject,
        string recipientEmail,
        string? recipientName,
        string? senderEmail,
        string? senderName,
        string? replyToEmail,
        string? replyToName,
        MessagingBodyReference bodyReference,
        string payloadJson,
        string metadataJson,
        string bodyPreview)
    {
        if (requestId == Guid.Empty)
        {
            throw new ArgumentException("Request id is required.", nameof(requestId));
        }

        if (string.IsNullOrWhiteSpace(channel))
        {
            throw new ArgumentException("Channel is required.", nameof(channel));
        }

        if (string.IsNullOrWhiteSpace(messageType))
        {
            throw new ArgumentException("Message type is required.", nameof(messageType));
        }

        if (string.IsNullOrWhiteSpace(templateKey))
        {
            throw new ArgumentException("Template key is required.", nameof(templateKey));
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Subject is required.", nameof(subject));
        }

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            throw new ArgumentException("Recipient email is required.", nameof(recipientEmail));
        }

        ArgumentNullException.ThrowIfNull(bodyReference);

        var normalizedChannel = channel.Trim().ToLowerInvariant();

        return new MessagingMessage
        {
            Id = requestId,
            Channel = TrimToLength(normalizedChannel, Rules.ChannelMaxLength),
            MessageType = TrimToLength(messageType, Rules.MessageTypeMaxLength),
            TemplateKey = TrimToLength(templateKey, Rules.TemplateKeyMaxLength),
            Subject = TrimToLength(subject, Rules.SubjectMaxLength),
            RecipientEmailAddress = TrimToLength(recipientEmail, Rules.EmailAddressMaxLength),
            RecipientName = TrimOptional(recipientName, Rules.NameMaxLength),
            SenderEmailAddress = TrimToLength(senderEmail ?? string.Empty, Rules.EmailAddressMaxLength),
            SenderName = TrimOptional(senderName, Rules.NameMaxLength),
            ReplyToEmailAddress = TrimOptional(replyToEmail, Rules.EmailAddressMaxLength),
            ReplyToName = TrimOptional(replyToName, Rules.NameMaxLength),
            BodyBlobPath = TrimToLength(bodyReference.BlobPath, Rules.BlobPathMaxLength),
            BodyContentType = TrimToLength(bodyReference.ContentType, Rules.ContentTypeMaxLength),
            BodySizeBytes = bodyReference.SizeInBytes,
            BodyChecksum = TrimToLength(bodyReference.Checksum, Rules.ChecksumMaxLength),
            PayloadJson = payloadJson ?? string.Empty,
            MetadataJson = metadataJson ?? string.Empty,
            BodyPreview = TrimToLength(bodyPreview ?? string.Empty, Rules.PreviewMaxLength)
        };
    }

    public void RefreshContent(
        string subject,
        MessagingBodyReference bodyReference,
        string payloadJson,
        string metadataJson,
        string bodyPreview)
    {
        Subject = TrimToLength(subject, Rules.SubjectMaxLength);
        BodyBlobPath = TrimToLength(bodyReference.BlobPath, Rules.BlobPathMaxLength);
        BodyContentType = TrimToLength(bodyReference.ContentType, Rules.ContentTypeMaxLength);
        BodySizeBytes = bodyReference.SizeInBytes;
        BodyChecksum = TrimToLength(bodyReference.Checksum, Rules.ChecksumMaxLength);
        PayloadJson = payloadJson ?? string.Empty;
        MetadataJson = metadataJson ?? string.Empty;
        BodyPreview = TrimToLength(bodyPreview ?? string.Empty, Rules.PreviewMaxLength);
    }

    public void RecordAttempt()
    {
        AttemptCount++;
    }

    public void MarkSubmitted(string providerName, string providerMessageId, DateTimeOffset submittedAt)
    {
        ProviderName = TrimToLength(providerName, Rules.ProviderNameMaxLength);
        ProviderMessageIdentifier = TrimOptional(providerMessageId, Rules.ProviderMessageIdMaxLength);
        SubmittedAt = submittedAt == default ? DateTimeOffset.UtcNow : submittedAt;
        Status = MessagingDeliveryStatus.Submitted;
        LastError = null;
    }

    public void MarkFailed(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        Status = MessagingDeliveryStatus.Failed;
        LastError = exception.ToString();
    }

    private static string TrimToLength(string value, int maxLength)
    {
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private static string? TrimOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    public static class Rules
    {
        public const int ChannelMaxLength = 32;
        public const int MessageTypeMaxLength = 512;
        public const int TemplateKeyMaxLength = 128;
        public const int SubjectMaxLength = 512;
        public const int EmailAddressMaxLength = 320;
        public const int NameMaxLength = 200;
        public const int ProviderNameMaxLength = 100;
        public const int ProviderMessageIdMaxLength = 200;
        public const int BlobPathMaxLength = 512;
        public const int ContentTypeMaxLength = 128;
        public const int ChecksumMaxLength = 128;
        public const int PreviewMaxLength = 512;
    }
}

public enum MessagingDeliveryStatus
{
    Pending = 0,
    Submitted = 1,
    Failed = 2,
    Delivered = 3,
    Opened = 4,
    SoftBounce = 5,
    HardBounce = 6
}

public static class MessagingDeliveryStatusExtensions
{
    public static bool IsTerminal(this MessagingDeliveryStatus status)
        => status is MessagingDeliveryStatus.Submitted
            or MessagingDeliveryStatus.Delivered
            or MessagingDeliveryStatus.Opened
            or MessagingDeliveryStatus.SoftBounce
            or MessagingDeliveryStatus.HardBounce;
}
