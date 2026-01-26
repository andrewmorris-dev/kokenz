using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Modules.Messaging.Options;
using Kokenz.Web.Modules.Messaging.Providers.Email;
using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Modules.Messaging.Storage;
using Kokenz.Web.Modules.Messaging.Templates.Models;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Modules.Messaging;

public sealed class EmailDispatchServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendAsync_CreatesMessageAndSubmits()
    {
        await using var db = BuildDb();
        var sender = new TestEmailSender();
        var storage = new TestMessageBodyStorage();
        var composer = new StubEmailComposer();
        var options = Options.Create(new MessagingOptions
        {
            Email = new MessagingEmailOptions
            {
                FromEmailAddress = "no-reply@kokenz.com",
                FromName = "Kokenz"
            }
        });
        var service = new EmailDispatchService(
            sender,
            storage,
            composer,
            db,
            options,
            NullLogger<EmailDispatchService>.Instance);

        var requestId = Guid.NewGuid();
        var content = new EmailContent(
            MessagingTemplateKeys.EmailConfirmation,
            "Confirm your email",
            "<p>Hi</p>",
            "Confirm your email",
            "Confirm your email");

        var request = new EmailDispatchRequest(
            requestId,
            "test.email",
            "user@example.com",
            "Test User",
            null,
            null,
            content,
            Payload: new { requestId },
            Metadata: new Dictionary<string, string> { ["test"] = "true" });

        await service.SendAsync(request, CancellationToken.None);

        var message = await db.MessagingMessages.AsNoTracking().SingleAsync();
        message.Id.ShouldBe(requestId);
        message.Status.ShouldBe(MessagingDeliveryStatus.Submitted);
        message.AttemptCount.ShouldBe(1);
        message.ProviderName.ShouldBe("Postmark");
        message.ProviderMessageIdentifier.ShouldBe("postmark-123");
        message.BodyBlobPath.ShouldBe(storage.LastReference!.BlobPath);
        sender.Requests.Count.ShouldBe(1);
        sender.Requests[0].FromEmailAddress.ShouldBe("no-reply@kokenz.com");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendAsync_SkipsWhenMessageAlreadyTerminal()
    {
        await using var db = BuildDb();
        var sender = new TestEmailSender();
        var storage = new TestMessageBodyStorage();
        var composer = new StubEmailComposer();
        var options = Options.Create(new MessagingOptions
        {
            Email = new MessagingEmailOptions
            {
                FromEmailAddress = "no-reply@kokenz.com"
            }
        });

        var requestId = Guid.NewGuid();
        var reference = new MessagingBodyReference
        {
            BlobPath = "messaging/email/2026/01/test.html",
            ContentType = "text/html",
            SizeInBytes = 10,
            Checksum = "ABC"
        };

        var existing = MessagingMessage.CreatePending(
            requestId,
            "email",
            "test.email",
            MessagingTemplateKeys.EmailConfirmation,
            "Confirm your email",
            "user@example.com",
            null,
            "no-reply@kokenz.com",
            null,
            null,
            null,
            reference,
            "{}",
            "{}",
            string.Empty);
        existing.MarkSubmitted("Postmark", "postmark-123", DateTimeOffset.UtcNow);
        db.MessagingMessages.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        var service = new EmailDispatchService(
            sender,
            storage,
            composer,
            db,
            options,
            NullLogger<EmailDispatchService>.Instance);

        var content = new EmailContent(
            MessagingTemplateKeys.EmailConfirmation,
            "Confirm your email",
            "<p>Hi</p>",
            "Confirm your email",
            "Confirm your email");

        var request = new EmailDispatchRequest(
            requestId,
            "test.email",
            "user@example.com",
            null,
            null,
            null,
            content,
            Payload: new { requestId },
            Metadata: null);

        await service.SendAsync(request, CancellationToken.None);

        sender.Requests.Count.ShouldBe(0);
        storage.StoreCalls.ShouldBe(0);
        var message = await db.MessagingMessages.AsNoTracking().SingleAsync();
        message.AttemptCount.ShouldBe(0);
        message.Status.ShouldBe(MessagingDeliveryStatus.Submitted);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendAsync_FailureMarksMessageAndRethrows()
    {
        await using var db = BuildDb();
        var sender = new TestEmailSender { ShouldThrow = true };
        var storage = new TestMessageBodyStorage();
        var composer = new StubEmailComposer();
        var options = Options.Create(new MessagingOptions
        {
            Email = new MessagingEmailOptions
            {
                FromEmailAddress = "no-reply@kokenz.com"
            }
        });
        var service = new EmailDispatchService(
            sender,
            storage,
            composer,
            db,
            options,
            NullLogger<EmailDispatchService>.Instance);

        var requestId = Guid.NewGuid();
        var content = new EmailContent(
            MessagingTemplateKeys.EmailConfirmation,
            "Confirm your email",
            "<p>Hi</p>",
            "Confirm your email",
            "Confirm your email");

        var request = new EmailDispatchRequest(
            requestId,
            "test.email",
            "user@example.com",
            null,
            null,
            null,
            content,
            Payload: new { requestId },
            Metadata: null);

        await Should.ThrowAsync<InvalidOperationException>(() => service.SendAsync(request, CancellationToken.None));

        var message = await db.MessagingMessages.AsNoTracking().SingleAsync();
        message.Status.ShouldBe(MessagingDeliveryStatus.Failed);
        message.AttemptCount.ShouldBe(1);
        message.LastError.ShouldNotBeNullOrWhiteSpace();
    }

    private static MessagingTestDbContext BuildDb()
    {
        var options = new DbContextOptionsBuilder<MessagingTestDbContext>()
            .UseInMemoryDatabase($"messaging-{Guid.NewGuid():N}")
            .Options;

        return new MessagingTestDbContext(options, new HandlerContextAccessor());
    }

    private sealed class TestEmailSender : IEmailSender
    {
        public bool ShouldThrow { get; set; }
        public List<EmailSendRequest> Requests { get; } = [];

        public Task<EmailSendResult> SendAsync(EmailSendRequest request, CancellationToken cancellationToken)
        {
            if (ShouldThrow)
            {
                throw new InvalidOperationException("Send failed.");
            }

            Requests.Add(request);
            return Task.FromResult(new EmailSendResult
            {
                ProviderMessageIdentifier = "postmark-123",
                SubmittedAt = DateTimeOffset.UtcNow
            });
        }
    }

    private sealed class TestMessageBodyStorage : IMessageBodyStorage
    {
        public MessagingBodyReference? LastReference { get; private set; }
        public int StoreCalls { get; private set; }

        public Task<MessagingBodyReference> StoreAsync(
            string channel,
            Guid messageId,
            string slug,
            string content,
            string contentType,
            CancellationToken cancellationToken)
        {
            StoreCalls++;
            LastReference = new MessagingBodyReference
            {
                BlobPath = $"messaging/{channel}/{messageId:N}.html",
                ContentType = contentType,
                SizeInBytes = content.Length,
                Checksum = "ABC"
            };

            return Task.FromResult(LastReference);
        }
    }

    private sealed class StubEmailComposer : IEmailComposer
    {
        public Task<EmailContent> ComposeEmailConfirmationAsync(EmailConfirmationTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposePasswordResetLinkAsync(PasswordResetLinkTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposePasswordResetCodeAsync(PasswordResetCodeTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposeWelcomeEmailAsync(WelcomeEmailTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposeParentPinResetAsync(ParentPinResetTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposeParentPinResetCompletedAsync(ParentPinResetCompletedTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));
    }
}
