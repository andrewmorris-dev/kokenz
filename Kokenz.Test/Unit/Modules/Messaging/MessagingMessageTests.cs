using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Modules.Messaging.Storage;

namespace Kokenz.Test.Unit.Modules.Messaging;

public sealed class MessagingMessageTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenRequestIdMissing()
    {
        var reference = CreateReference();

        Should.Throw<ArgumentException>(() => MessagingMessage.CreatePending(
            Guid.Empty,
            "email",
            "message.type",
            "template.key",
            "Subject",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenChannelMissing()
    {
        var reference = CreateReference();

        Should.Throw<ArgumentException>(() => MessagingMessage.CreatePending(
            Guid.NewGuid(),
            " ",
            "message.type",
            "template.key",
            "Subject",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenMessageTypeMissing()
    {
        var reference = CreateReference();

        Should.Throw<ArgumentException>(() => MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            " ",
            "template.key",
            "Subject",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenTemplateKeyMissing()
    {
        var reference = CreateReference();

        Should.Throw<ArgumentException>(() => MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            "message.type",
            " ",
            "Subject",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenSubjectMissing()
    {
        var reference = CreateReference();

        Should.Throw<ArgumentException>(() => MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            "message.type",
            "template.key",
            " ",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenRecipientMissing()
    {
        var reference = CreateReference();

        Should.Throw<ArgumentException>(() => MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            "message.type",
            "template.key",
            "Subject",
            " ",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_ThrowsWhenBodyReferenceMissing()
    {
        Should.Throw<ArgumentNullException>(() => MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            "message.type",
            "template.key",
            "Subject",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            null!,
            "{}",
            "{}",
            "Preview"));
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_TrimsAndNormalizesValues()
    {
        var channel = "  " + new string('E', MessagingMessage.Rules.ChannelMaxLength + 5) + " ";
        var messageType = "  " + new string('T', MessagingMessage.Rules.MessageTypeMaxLength + 10) + " ";
        var templateKey = " " + new string('K', MessagingMessage.Rules.TemplateKeyMaxLength + 10) + " ";
        var subject = " " + new string('S', MessagingMessage.Rules.SubjectMaxLength + 10) + " ";
        var recipient = "  recipient@example.com  ";
        var recipientName = "  " + new string('R', MessagingMessage.Rules.NameMaxLength + 10) + " ";
        var sender = "  sender@example.com  ";
        var senderName = "  " + new string('N', MessagingMessage.Rules.NameMaxLength + 10) + " ";
        var replyTo = "  reply@example.com  ";
        var replyToName = "  " + new string('P', MessagingMessage.Rules.NameMaxLength + 10) + " ";
        var reference = new MessagingBodyReference
        {
            BlobPath = " " + new string('B', MessagingMessage.Rules.BlobPathMaxLength + 10) + " ",
            ContentType = " " + new string('C', MessagingMessage.Rules.ContentTypeMaxLength + 10) + " ",
            SizeInBytes = 42,
            Checksum = " " + new string('X', MessagingMessage.Rules.ChecksumMaxLength + 10) + " "
        };

        var payload = (string?)null;
        var metadata = (string?)null;
        var preview = " " + new string('V', MessagingMessage.Rules.PreviewMaxLength + 10) + " ";

        var message = MessagingMessage.CreatePending(
            Guid.NewGuid(),
            channel,
            messageType,
            templateKey,
            subject,
            recipient,
            recipientName,
            sender,
            senderName,
            replyTo,
            replyToName,
            reference,
            payload!,
            metadata!,
            preview);

        message.Channel.ShouldBe(new string('e', MessagingMessage.Rules.ChannelMaxLength));
        message.MessageType.Length.ShouldBe(MessagingMessage.Rules.MessageTypeMaxLength);
        message.TemplateKey.Length.ShouldBe(MessagingMessage.Rules.TemplateKeyMaxLength);
        message.Subject.Length.ShouldBe(MessagingMessage.Rules.SubjectMaxLength);
        message.RecipientEmailAddress.ShouldBe("recipient@example.com");
        message.RecipientName!.Length.ShouldBe(MessagingMessage.Rules.NameMaxLength);
        message.SenderEmailAddress.ShouldBe("sender@example.com");
        message.SenderName!.Length.ShouldBe(MessagingMessage.Rules.NameMaxLength);
        message.ReplyToEmailAddress.ShouldBe("reply@example.com");
        message.ReplyToName!.Length.ShouldBe(MessagingMessage.Rules.NameMaxLength);
        message.BodyBlobPath.Length.ShouldBe(MessagingMessage.Rules.BlobPathMaxLength);
        message.BodyContentType.Length.ShouldBe(MessagingMessage.Rules.ContentTypeMaxLength);
        message.BodySizeBytes.ShouldBe(reference.SizeInBytes);
        message.BodyChecksum.Length.ShouldBe(MessagingMessage.Rules.ChecksumMaxLength);
        message.PayloadJson.ShouldBe(string.Empty);
        message.MetadataJson.ShouldBe(string.Empty);
        message.BodyPreview.Length.ShouldBe(MessagingMessage.Rules.PreviewMaxLength);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void CreatePending_OptionalFieldsNullWhenWhitespace()
    {
        var reference = CreateReference();

        var message = MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            "message.type",
            "template.key",
            "Subject",
            "recipient@example.com",
            " ",
            "sender@example.com",
            " ",
            " ",
            " ",
            reference,
            "{}",
            "{}",
            "Preview");

        message.RecipientName.ShouldBeNull();
        message.SenderName.ShouldBeNull();
        message.ReplyToEmailAddress.ShouldBeNull();
        message.ReplyToName.ShouldBeNull();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void RefreshContent_UpdatesAndTrims()
    {
        var reference = CreateReference();
        var message = MessagingMessage.CreatePending(
            Guid.NewGuid(),
            "email",
            "message.type",
            "template.key",
            "Subject",
            "recipient@example.com",
            "Recipient",
            "sender@example.com",
            "Sender",
            null,
            null,
            reference,
            "{}",
            "{}",
            "Preview");

        var updatedReference = new MessagingBodyReference
        {
            BlobPath = " " + new string('B', MessagingMessage.Rules.BlobPathMaxLength + 10) + " ",
            ContentType = " " + new string('C', MessagingMessage.Rules.ContentTypeMaxLength + 10) + " ",
            SizeInBytes = 900,
            Checksum = " " + new string('X', MessagingMessage.Rules.ChecksumMaxLength + 10) + " "
        };
        var subject = " " + new string('S', MessagingMessage.Rules.SubjectMaxLength + 10) + " ";
        var preview = " " + new string('V', MessagingMessage.Rules.PreviewMaxLength + 10) + " ";

        message.RefreshContent(subject, updatedReference, null!, null!, preview);

        message.Subject.Length.ShouldBe(MessagingMessage.Rules.SubjectMaxLength);
        message.BodyBlobPath.Length.ShouldBe(MessagingMessage.Rules.BlobPathMaxLength);
        message.BodyContentType.Length.ShouldBe(MessagingMessage.Rules.ContentTypeMaxLength);
        message.BodySizeBytes.ShouldBe(updatedReference.SizeInBytes);
        message.BodyChecksum.Length.ShouldBe(MessagingMessage.Rules.ChecksumMaxLength);
        message.PayloadJson.ShouldBe(string.Empty);
        message.MetadataJson.ShouldBe(string.Empty);
        message.BodyPreview.Length.ShouldBe(MessagingMessage.Rules.PreviewMaxLength);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void RecordAttempt_IncrementsCount()
    {
        var message = CreateMessage();

        message.RecordAttempt();
        message.RecordAttempt();

        message.AttemptCount.ShouldBe(2);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void MarkSubmitted_SetsProviderDataAndClearsErrors()
    {
        var message = CreateMessage();
        message.MarkFailed(new InvalidOperationException("boom"));

        var submittedAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        message.MarkSubmitted(" Postmark ", " message-123 ", submittedAt);

        message.ProviderName.ShouldBe("Postmark");
        message.ProviderMessageIdentifier.ShouldBe("message-123");
        message.SubmittedAt.ShouldBe(submittedAt);
        message.Status.ShouldBe(MessagingDeliveryStatus.Submitted);
        message.LastError.ShouldBeNull();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void MarkFailed_SetsStatusAndError()
    {
        var message = CreateMessage();

        message.MarkFailed(new InvalidOperationException("boom"));

        message.Status.ShouldBe(MessagingDeliveryStatus.Failed);
        message.LastError.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void MarkFailed_ThrowsWhenExceptionMissing()
    {
        var message = CreateMessage();

        Should.Throw<ArgumentNullException>(() => message.MarkFailed(null!));
    }

    [Theory]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    [InlineData(MessagingDeliveryStatus.Pending, false)]
    [InlineData(MessagingDeliveryStatus.Submitted, true)]
    [InlineData(MessagingDeliveryStatus.Failed, false)]
    [InlineData(MessagingDeliveryStatus.Delivered, true)]
    [InlineData(MessagingDeliveryStatus.Opened, true)]
    [InlineData(MessagingDeliveryStatus.SoftBounce, true)]
    [InlineData(MessagingDeliveryStatus.HardBounce, true)]
    public void IsTerminal_ReportsExpectedState(MessagingDeliveryStatus status, bool isTerminal)
    {
        status.IsTerminal().ShouldBe(isTerminal);
    }

    private static MessagingBodyReference CreateReference() => new()
    {
        BlobPath = "messaging/email/2026/02/message.html",
        ContentType = "text/html",
        SizeInBytes = 120,
        Checksum = "ABC"
    };

    private static MessagingMessage CreateMessage() => MessagingMessage.CreatePending(
        Guid.NewGuid(),
        "email",
        "message.type",
        "template.key",
        "Subject",
        "recipient@example.com",
        "Recipient",
        "sender@example.com",
        "Sender",
        null,
        null,
        CreateReference(),
        "{}",
        "{}",
        "Preview");
}
