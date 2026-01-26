using System.Text.Json;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Platform.Core.Outbox;

public sealed class OutboxProcessorTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task UnknownEventTypeMovesMessageToDeadLetter()
    {
        var message = CreateMessage("Missing.Event.Type", "{}");
        var queue = new TestOutboxQueue([message]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 1 });

        await processor.ProcessBatchAsync(5, TimeSpan.FromSeconds(30), CancellationToken.None);

        message.Status.ShouldBe(OutboxStatus.Dead);
        message.LastError.ShouldNotBeNull();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DeserializationFailureMovesMessageToDeadLetter()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        var eventName = typeof(SuccessEvent).FullName ?? nameof(SuccessEvent);
        registry.RegisterEvent(eventName, typeof(SuccessEvent));

        var message = CreateMessage(eventName, "not-json");
        var queue = new TestOutboxQueue([message]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry);

        await processor.ProcessBatchAsync(5, TimeSpan.FromSeconds(30), CancellationToken.None);

        message.Status.ShouldBe(OutboxStatus.Dead);
        message.LastError.ShouldNotBeNull();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task HandlerFailureSchedulesRetry()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        var eventName = typeof(FailEvent).FullName ?? nameof(FailEvent);
        registry.RegisterEvent(eventName, typeof(FailEvent));

        var message = CreateMessage(eventName, JsonSerializer.Serialize(new FailEvent(Guid.NewGuid())));
        var queue = new TestOutboxQueue([message]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 3 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<FailEvent>>(new FailHandler());
        });

        var before = DateTimeOffset.UtcNow;
        await processor.ProcessBatchAsync(5, TimeSpan.FromSeconds(30), CancellationToken.None);

        message.Status.ShouldBe(OutboxStatus.Pending);
        message.LastError.ShouldNotBeNull();
        message.NextAttemptOn.ShouldBeGreaterThan(before);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task HandlerFailureMovesMessageToDeadLetterWhenAttemptsExceeded()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        var eventName = typeof(FailEvent).FullName ?? nameof(FailEvent);
        registry.RegisterEvent(eventName, typeof(FailEvent));

        var message = CreateMessage(eventName, JsonSerializer.Serialize(new FailEvent(Guid.NewGuid())));
        var queue = new TestOutboxQueue([message]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<FailEvent>>(new FailHandler());
        });

        await processor.ProcessBatchAsync(5, TimeSpan.FromSeconds(30), CancellationToken.None);

        message.Status.ShouldBe(OutboxStatus.Dead);
        message.LastError.ShouldNotBeNull();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ProcessesRemainingMessagesWhenOneFails()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        registry.RegisterEvent(typeof(SuccessEvent).FullName ?? nameof(SuccessEvent), typeof(SuccessEvent));
        registry.RegisterEvent(typeof(FailEvent).FullName ?? nameof(FailEvent), typeof(FailEvent));

        var successMessage = CreateMessage(
            typeof(SuccessEvent).FullName ?? nameof(SuccessEvent),
            JsonSerializer.Serialize(new SuccessEvent(Guid.NewGuid())));
        var failMessage = CreateMessage(
            typeof(FailEvent).FullName ?? nameof(FailEvent),
            JsonSerializer.Serialize(new FailEvent(Guid.NewGuid())));

        var queue = new TestOutboxQueue([failMessage, successMessage]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 2 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<SuccessEvent>>(new SuccessHandler());
            handlers.AddSingleton<IEventHandler<FailEvent>>(new FailHandler());
        });

        await processor.ProcessBatchAsync(5, TimeSpan.FromSeconds(30), CancellationToken.None);

        failMessage.Status.ShouldBe(OutboxStatus.Pending);
        successMessage.Status.ShouldBe(OutboxStatus.Processed);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ProcessBatchFiltersByMessageType()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        registry.RegisterEvent(typeof(SuccessEvent).FullName ?? nameof(SuccessEvent), typeof(SuccessEvent));
        registry.RegisterEvent(typeof(OtherEvent).FullName ?? nameof(OtherEvent), typeof(OtherEvent));

        var successMessage = CreateMessage(
            typeof(SuccessEvent).FullName ?? nameof(SuccessEvent),
            JsonSerializer.Serialize(new SuccessEvent(Guid.NewGuid())));
        var otherMessage = CreateMessage(
            typeof(OtherEvent).FullName ?? nameof(OtherEvent),
            JsonSerializer.Serialize(new OtherEvent(Guid.NewGuid())));

        var queue = new TestOutboxQueue([successMessage, otherMessage]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<SuccessEvent>>(new SuccessHandler());
            handlers.AddSingleton<IEventHandler<OtherEvent>>(new OtherHandler());
        });

        await processor.ProcessBatchAsync(
            5,
            TimeSpan.FromSeconds(30),
            new[] { typeof(OtherEvent).FullName ?? nameof(OtherEvent) },
            CancellationToken.None);

        successMessage.Status.ShouldBe(OutboxStatus.Pending);
        otherMessage.Status.ShouldBe(OutboxStatus.Processed);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task PropagatesHandlerContextFromOutboxMessage()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        registry.RegisterEvent(typeof(ContextEvent).FullName ?? nameof(ContextEvent), typeof(ContextEvent));

        var message = CreateMessage(
            typeof(ContextEvent).FullName ?? nameof(ContextEvent),
            JsonSerializer.Serialize(new ContextEvent(Guid.NewGuid())),
            correlationId: "corr-123",
            dedupKey: "dedup-456");

        var accessor = new HandlerContextAccessor();
        var handler = new ContextHandler(accessor);
        var queue = new TestOutboxQueue([message]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IHandlerContextAccessor>(accessor);
            handlers.AddSingleton<IEventHandler<ContextEvent>>(handler);
        });

        await processor.ProcessBatchAsync(5, TimeSpan.FromSeconds(30), CancellationToken.None);

        handler.Observed.ShouldNotBeNull();
        handler.Observed!.CorrelationId.ShouldBe("corr-123");
        handler.Observed.IdempotencyKey.ShouldBe("dedup-456");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task RenewsLockWhileProcessing()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        registry.RegisterEvent(typeof(DelayEvent).FullName ?? nameof(DelayEvent), typeof(DelayEvent));

        var message = CreateMessage(
            typeof(DelayEvent).FullName ?? nameof(DelayEvent),
            JsonSerializer.Serialize(new DelayEvent(Guid.NewGuid())));
        var queue = new TestOutboxQueue([message]);

        var processor = BuildProcessor(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<DelayEvent>>(new DelayHandler(TimeSpan.FromSeconds(2)));
        });

        await processor.ProcessBatchAsync(1, TimeSpan.FromSeconds(2), CancellationToken.None);

        queue.ExtendCount.ShouldBeGreaterThan(0);
    }

    private static IOutboxProcessor BuildProcessor(
        TestOutboxQueue queue,
        OutboxWorkerOptions options,
        IEventRegistry? registry = null,
        Action<IServiceCollection>? handlers = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHandlerContextAccessor, HandlerContextAccessor>();
        services.AddSingleton<IOutboxQueue>(queue);
        services.AddSingleton<IEventRegistry>(registry ?? new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>()));
        services.AddSingleton<IEventDispatcher, EventDispatcher>();
        services.AddSingleton<IOptions<OutboxWorkerOptions>>(Options.Create(options));
        services.AddSingleton<IOutboxProcessor, OutboxProcessor>();

        handlers?.Invoke(services);

        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOutboxProcessor>();
    }

    private static OutboxMessage CreateMessage(string messageType, string payloadJson, string? correlationId = null, string? dedupKey = null) =>
        OutboxMessage.Create(messageType, payloadJson, headersJson: null, correlationId: correlationId, dedupKey: dedupKey);

    [OutboxEvent("test.outbox.success")]
    private sealed record SuccessEvent(Guid Id) : IOutboxEvent;

    [OutboxEvent("test.outbox.fail")]
    private sealed record FailEvent(Guid Id) : IOutboxEvent;

    [OutboxEvent("test.outbox.context")]
    private sealed record ContextEvent(Guid Id) : IOutboxEvent;

    [OutboxEvent("test.outbox.other")]
    private sealed record OtherEvent(Guid Id) : IOutboxEvent;

    [OutboxEvent("test.outbox.delay")]
    private sealed record DelayEvent(Guid Id) : IOutboxEvent;

    private sealed class SuccessHandler : IEventHandler<SuccessEvent>
    {
        public Task Handle(SuccessEvent @event, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FailHandler : IEventHandler<FailEvent>
    {
        public Task Handle(FailEvent @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("boom");
    }

    private sealed class ContextHandler : IEventHandler<ContextEvent>
    {
        private readonly IHandlerContextAccessor _accessor;

        public ContextHandler(IHandlerContextAccessor accessor)
        {
            _accessor = accessor;
        }

        public HandlerContext? Observed { get; private set; }

        public Task Handle(ContextEvent @event, CancellationToken cancellationToken)
        {
            Observed = _accessor.Current;
            return Task.CompletedTask;
        }
    }

    private sealed class OtherHandler : IEventHandler<OtherEvent>
    {
        public Task Handle(OtherEvent @event, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class DelayHandler : IEventHandler<DelayEvent>
    {
        private readonly TimeSpan _delay;

        public DelayHandler()
            : this(TimeSpan.Zero)
        {
        }

        public DelayHandler(TimeSpan delay)
        {
            _delay = delay;
        }

        public async Task Handle(DelayEvent @event, CancellationToken cancellationToken)
        {
            await Task.Delay(_delay, cancellationToken);
        }
    }

    private sealed class TestOutboxQueue : IOutboxQueue
    {
        private readonly IReadOnlyList<OutboxMessage> _batch;
        private bool _returned;
        public int ExtendCount { get; private set; }

        public TestOutboxQueue(IReadOnlyList<OutboxMessage> batch)
        {
            _batch = batch;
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
            if (_returned || _batch.Count == 0)
            {
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(Array.Empty<OutboxMessage>());
            }

            var selection = _batch.AsEnumerable();
            if (messageTypes is { Count: > 0 })
            {
                var allowed = new HashSet<string>(messageTypes, StringComparer.Ordinal);
                selection = selection.Where(message => allowed.Contains(message.MessageType));
            }

            var selected = selection.Take(Math.Max(0, batchSize)).ToList();
            if (selected.Count == 0)
            {
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(Array.Empty<OutboxMessage>());
            }

            _returned = true;
            var lockId = Guid.NewGuid().ToString("N");
            var lockedUntil = DateTimeOffset.UtcNow.Add(lockDuration);

            foreach (var message in selected)
            {
                message.MarkProcessing(lockId, lockedUntil);
            }

            return Task.FromResult<IReadOnlyList<OutboxMessage>>(selected);
        }

        public Task MarkProcessedAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            message.MarkProcessed();
            return Task.CompletedTask;
        }

        public Task<bool> ExtendLockAsync(OutboxMessage message, DateTimeOffset unlockedOn, CancellationToken cancellationToken)
        {
            ExtendCount++;
            return Task.FromResult(true);
        }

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
