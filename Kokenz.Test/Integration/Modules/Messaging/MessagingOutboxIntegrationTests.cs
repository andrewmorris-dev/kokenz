using System.Text.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Messaging.Data;
using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Modules.Messaging.Options;
using Kokenz.Web.Modules.Messaging.Providers.Email;
using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Modules.Messaging.Storage;
using Kokenz.Web.Modules.Messaging.Templates.Models;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using AuthEmailConfirmationRequested = Kokenz.Web.Shared.Auth.Users.Events.EmailConfirmationRequested;
using AuthPasswordResetLinkRequested = Kokenz.Web.Shared.Auth.Users.Events.PasswordResetLinkRequested;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Integration.Modules.Messaging;

public sealed class MessagingOutboxIntegrationTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task OutboxDispatchesAuthEmailConfirmationAndPersistsMessage()
    {
        var requestId = Guid.NewGuid();
        var @event = new AuthEmailConfirmationRequested(
            Guid.NewGuid(),
            "parent@example.com",
            "https://example.com/confirm",
            DateTimeOffset.UtcNow,
            requestId);

        var messageType = OutboxEventName.Resolve(typeof(AuthEmailConfirmationRequested));
        var payload = JsonSerializer.Serialize(@event, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var outboxMessage = OutboxMessage.Create(
            messageType,
            payload,
            headersJson: null,
            correlationId: null,
            dedupKey: requestId.ToString("N"));

        var queue = new TestOutboxQueue([outboxMessage]);
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        registry.RegisterEvent(messageType, typeof(AuthEmailConfirmationRequested));

        var sender = new TestEmailSender();
        var storage = new TestMessageBodyStorage();
        var composer = new TestEmailComposer();
        var databaseRoot = new InMemoryDatabaseRoot();
        var databaseName = $"messaging-{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHandlerContextAccessor, HandlerContextAccessor>();
        services.AddSingleton<IEventRegistry>(registry);
        services.AddScoped<IEventDispatcher, EventDispatcher>();
        services.AddSingleton<IOutboxQueue>(queue);
        services.AddSingleton<IOptions<OutboxWorkerOptions>>(Options.Create(new OutboxWorkerOptions { MaxAttempts = 1 }));
        services.AddSingleton<IOutboxProcessor, OutboxProcessor>();

        services.AddSingleton<IEmailSender>(sender);
        services.AddScoped<IMessageBodyStorage>(_ => storage);
        services.AddScoped<IEmailComposer>(_ => composer);
        services.AddSingleton<IOptions<MessagingOptions>>(Options.Create(new MessagingOptions
        {
            Email = new MessagingEmailOptions
            {
                FromEmailAddress = "no-reply@kokenz.com"
            }
        }));
        services.AddScoped<EmailDispatchService>();
        services.AddScoped<IEventHandler<AuthEmailConfirmationRequested>, Kokenz.Web.Modules.Messaging.App.Emails.AuthEmailConfirmationRequestedHandler>();

        services.AddDbContext<MessagingTestDbContext>(options =>
            options.UseInMemoryDatabase(databaseName, databaseRoot));
        services.AddScoped<IModuleDb>(sp => sp.GetRequiredService<MessagingTestDbContext>());

        using var provider = services.BuildServiceProvider();
        using (var handlerScope = provider.CreateScope())
        {
            var handlers = handlerScope.ServiceProvider
                .GetServices<IEventHandler<AuthEmailConfirmationRequested>>()
                .ToList();
            handlers.Count.ShouldBe(1);
        }

        var processor = provider.GetRequiredService<IOutboxProcessor>();

        await processor.ProcessBatchAsync(1, TimeSpan.FromSeconds(5), CancellationToken.None);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MessagingTestDbContext>();
        outboxMessage.Status.ShouldBe(OutboxStatus.Processed, outboxMessage.LastError ?? "outbox not processed");
        sender.Requests.Count.ShouldBe(1);
        var messages = await db.MessagingMessages.AsNoTracking().ToListAsync();
        messages.Count.ShouldBe(1, outboxMessage.LastError);
        var saved = messages.Single();

        saved.Id.ShouldBe(requestId);
        saved.Status.ShouldBe(MessagingDeliveryStatus.Submitted);
        saved.TemplateKey.ShouldBe(MessagingTemplateKeys.EmailConfirmation);
        sender.Requests.Count.ShouldBe(1);
        storage.StoreCalls.ShouldBe(1);
        queue.ProcessedCount.ShouldBe(1);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task OutboxDispatchesAuthPasswordResetLinkAndPersistsMessage()
    {
        var requestId = Guid.NewGuid();
        var @event = new AuthPasswordResetLinkRequested(
            Guid.NewGuid(),
            "parent@example.com",
            "https://example.com/reset",
            DateTimeOffset.UtcNow,
            requestId);

        var messageType = OutboxEventName.Resolve(typeof(AuthPasswordResetLinkRequested));
        var payload = JsonSerializer.Serialize(@event, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var outboxMessage = OutboxMessage.Create(
            messageType,
            payload,
            headersJson: null,
            correlationId: null,
            dedupKey: requestId.ToString("N"));

        var queue = new TestOutboxQueue([outboxMessage]);
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        registry.RegisterEvent(messageType, typeof(AuthPasswordResetLinkRequested));

        var sender = new TestEmailSender();
        var storage = new TestMessageBodyStorage();
        var composer = new TestEmailComposer();
        var databaseRoot = new InMemoryDatabaseRoot();
        var databaseName = $"messaging-{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHandlerContextAccessor, HandlerContextAccessor>();
        services.AddSingleton<IEventRegistry>(registry);
        services.AddScoped<IEventDispatcher, EventDispatcher>();
        services.AddSingleton<IOutboxQueue>(queue);
        services.AddSingleton<IOptions<OutboxWorkerOptions>>(Options.Create(new OutboxWorkerOptions { MaxAttempts = 1 }));
        services.AddSingleton<IOutboxProcessor, OutboxProcessor>();

        services.AddSingleton<IEmailSender>(sender);
        services.AddScoped<IMessageBodyStorage>(_ => storage);
        services.AddScoped<IEmailComposer>(_ => composer);
        services.AddSingleton<IOptions<MessagingOptions>>(Options.Create(new MessagingOptions
        {
            Email = new MessagingEmailOptions
            {
                FromEmailAddress = "no-reply@kokenz.com"
            }
        }));
        services.AddScoped<EmailDispatchService>();
        services.AddScoped<IEventHandler<AuthPasswordResetLinkRequested>, Kokenz.Web.Modules.Messaging.App.Emails.AuthPasswordResetLinkRequestedHandler>();

        services.AddDbContext<MessagingTestDbContext>(options =>
            options.UseInMemoryDatabase(databaseName, databaseRoot));
        services.AddScoped<IModuleDb>(sp => sp.GetRequiredService<MessagingTestDbContext>());

        using var provider = services.BuildServiceProvider();
        using (var handlerScope = provider.CreateScope())
        {
            var handlers = handlerScope.ServiceProvider
                .GetServices<IEventHandler<AuthPasswordResetLinkRequested>>()
                .ToList();
            handlers.Count.ShouldBe(1);
        }

        var processor = provider.GetRequiredService<IOutboxProcessor>();

        await processor.ProcessBatchAsync(1, TimeSpan.FromSeconds(5), CancellationToken.None);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MessagingTestDbContext>();
        outboxMessage.Status.ShouldBe(OutboxStatus.Processed, outboxMessage.LastError ?? "outbox not processed");
        sender.Requests.Count.ShouldBe(1);
        var messages = await db.MessagingMessages.AsNoTracking().ToListAsync();
        messages.Count.ShouldBe(1, outboxMessage.LastError);
        var saved = messages.Single();

        saved.Id.ShouldBe(requestId);
        saved.Status.ShouldBe(MessagingDeliveryStatus.Submitted);
        saved.TemplateKey.ShouldBe(MessagingTemplateKeys.PasswordResetLink);
        sender.Requests.Count.ShouldBe(1);
        storage.StoreCalls.ShouldBe(1);
        queue.ProcessedCount.ShouldBe(1);
    }

    private sealed class TestEmailSender : IEmailSender
    {
        public List<EmailSendRequest> Requests { get; } = [];

        public Task<EmailSendResult> SendAsync(EmailSendRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new EmailSendResult
            {
                ProviderMessageIdentifier = "postmark-test",
                SubmittedAt = DateTimeOffset.UtcNow
            });
        }
    }

    private sealed class TestMessageBodyStorage : IMessageBodyStorage
    {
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
            return Task.FromResult(new MessagingBodyReference
            {
                BlobPath = $"messaging/{channel}/{messageId:N}.html",
                ContentType = contentType,
                SizeInBytes = content.Length,
                Checksum = "ABC"
            });
        }
    }

    private sealed class TestEmailComposer : IEmailComposer
    {
        public Task<EmailContent> ComposeEmailConfirmationAsync(EmailConfirmationTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent(
                MessagingTemplateKeys.EmailConfirmation,
                "Confirm your email",
                "<p>Hi</p>",
                "Confirm your email",
                "Confirm your email"));

        public Task<EmailContent> ComposePasswordResetLinkAsync(PasswordResetLinkTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent(
                MessagingTemplateKeys.PasswordResetLink,
                "Reset your password",
                "<p>reset</p>",
                "Reset your password",
                "Reset your password"));

        public Task<EmailContent> ComposePasswordResetCodeAsync(PasswordResetCodeTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposeWelcomeEmailAsync(WelcomeEmailTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposeParentPinResetAsync(ParentPinResetTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));

        public Task<EmailContent> ComposeParentPinResetCompletedAsync(ParentPinResetCompletedTemplateModel model, CancellationToken cancellationToken)
            => Task.FromResult(new EmailContent("stub", "stub", "<p>stub</p>", "stub", "stub"));
    }

    private sealed class TestOutboxQueue : IOutboxQueue
    {
        private readonly IReadOnlyList<OutboxMessage> _messages;
        private bool _claimed;
        public int ProcessedCount { get; private set; }

        public TestOutboxQueue(IReadOnlyList<OutboxMessage> messages)
        {
            _messages = messages;
        }

        public void Enqueue(IOutboxEvent @event, string? dedupKey = null, IReadOnlyDictionary<string, string>? headers = null)
        {
            throw new NotSupportedException("Test outbox queue does not support enqueue.");
        }

        public Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
            int batchSize,
            TimeSpan lockDuration,
            CancellationToken cancellationToken) =>
            ClaimBatchAsync(batchSize, lockDuration, messageTypes: null, cancellationToken);

        public Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
            int batchSize,
            TimeSpan lockDuration,
            IReadOnlyCollection<string>? messageTypes,
            CancellationToken cancellationToken)
        {
            if (_claimed || _messages.Count == 0)
            {
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(Array.Empty<OutboxMessage>());
            }

            _claimed = true;
            var lockId = Guid.NewGuid().ToString("N");
            var lockedUntil = DateTimeOffset.UtcNow.Add(lockDuration);

            foreach (var message in _messages)
            {
                message.MarkProcessing(lockId, lockedUntil);
            }

            return Task.FromResult(_messages);
        }

        public Task MarkProcessedAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            ProcessedCount++;
            message.MarkProcessed();
            return Task.CompletedTask;
        }

        public Task<bool> ExtendLockAsync(OutboxMessage message, DateTimeOffset unlockedOn, CancellationToken cancellationToken)
            => Task.FromResult(true);

        public Task MarkFailedAsync(OutboxMessage message, Exception exception, DateTimeOffset nextAttemptOn, CancellationToken cancellationToken)
        {
            message.MarkFailed(exception.ToString(), nextAttemptOn);
            return Task.CompletedTask;
        }

        public Task MarkDeadAsync(OutboxMessage message, Exception exception, CancellationToken cancellationToken)
        {
            message.MarkDead(exception.ToString());
            return Task.CompletedTask;
        }
    }
}
