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

public sealed class OutboxWorkerTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DisabledWorkerDoesNotClaimMessages()
    {
        var message = CreateMessage("Test.Disabled", "{}");
        var queue = new TestOutboxQueue([message]);

        var worker = BuildWorker(queue, new OutboxWorkerOptions { Enabled = false });

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        queue.ClaimCount.ShouldBe(0);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task UnknownEventTypeMovesMessageToDeadLetter()
    {
        var message = CreateMessage("Missing.Event.Type", "{}");
        var queue = new TestOutboxQueue([message]);
        queue.DeadSignal = new TaskCompletionSource<(OutboxMessage, Exception)>();

        var worker = BuildWorker(queue, new OutboxWorkerOptions { MaxAttempts = 1 });

        await RunWorkerUntilAsync(worker, queue.DeadSignal.Task);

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
        var queue = new TestOutboxQueue([message]) { DeadSignal = new TaskCompletionSource<(OutboxMessage, Exception)>() };

        var worker = BuildWorker(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry);

        await RunWorkerUntilAsync(worker, queue.DeadSignal.Task);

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
        var queue = new TestOutboxQueue([message])
        {
            FailedSignal = new TaskCompletionSource<(OutboxMessage, Exception, DateTimeOffset)>()
        };

        var worker = BuildWorker(queue, new OutboxWorkerOptions { MaxAttempts = 3 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<FailEvent>>(new FailHandler());
        });

        var before = DateTimeOffset.UtcNow;
        var failure = await RunWorkerUntilAsync(worker, queue.FailedSignal.Task);

        failure.Message.Status.ShouldBe(OutboxStatus.Pending);
        failure.Message.LastError.ShouldNotBeNull();
        failure.NextAttemptOn.ShouldBeGreaterThan(before);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task HandlerFailureMovesMessageToDeadLetterWhenAttemptsExceeded()
    {
        var registry = new EventRegistry(LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>());
        var eventName = typeof(FailEvent).FullName ?? nameof(FailEvent);
        registry.RegisterEvent(eventName, typeof(FailEvent));

        var message = CreateMessage(eventName, JsonSerializer.Serialize(new FailEvent(Guid.NewGuid())));
        var queue = new TestOutboxQueue([message]) { DeadSignal = new TaskCompletionSource<(OutboxMessage, Exception)>() };

        var worker = BuildWorker(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<FailEvent>>(new FailHandler());
        });

        await RunWorkerUntilAsync(worker, queue.DeadSignal.Task);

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

        var queue = new TestOutboxQueue([failMessage, successMessage])
        {
            FailedSignal = new TaskCompletionSource<(OutboxMessage, Exception, DateTimeOffset)>(),
            ProcessedSignal = new TaskCompletionSource<OutboxMessage>()
        };

        var worker = BuildWorker(queue, new OutboxWorkerOptions { MaxAttempts = 2 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IEventHandler<SuccessEvent>>(new SuccessHandler());
            handlers.AddSingleton<IEventHandler<FailEvent>>(new FailHandler());
        });

        await RunWorkerUntilAsync(worker, Task.WhenAll(queue.FailedSignal.Task, queue.ProcessedSignal.Task));

        failMessage.Status.ShouldBe(OutboxStatus.Pending);
        successMessage.Status.ShouldBe(OutboxStatus.Processed);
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
        var queue = new TestOutboxQueue([message]) { ProcessedSignal = new TaskCompletionSource<OutboxMessage>() };

        var worker = BuildWorker(queue, new OutboxWorkerOptions { MaxAttempts = 1 }, registry: registry, handlers =>
        {
            handlers.AddSingleton<IHandlerContextAccessor>(accessor);
            handlers.AddSingleton<IEventHandler<ContextEvent>>(handler);
        });

        await RunWorkerUntilAsync(worker, queue.ProcessedSignal.Task);

        handler.Observed.ShouldNotBeNull();
        handler.Observed!.CorrelationId.ShouldBe("corr-123");
        handler.Observed.IdempotencyKey.ShouldBe("dedup-456");
    }

    private static OutboxWorker BuildWorker(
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

        handlers?.Invoke(services);

        var provider = services.BuildServiceProvider();
        var logger = provider.GetRequiredService<ILogger<OutboxWorker>>();
        return new OutboxWorker(provider, Options.Create(options), logger);
    }

    private static async Task RunWorkerUntilAsync(OutboxWorker worker, Task signal)
    {
        await worker.StartAsync(CancellationToken.None);
        await signal.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);
    }

    private static async Task<T> RunWorkerUntilAsync<T>(OutboxWorker worker, Task<T> signal)
    {
        await worker.StartAsync(CancellationToken.None);
        var result = await signal.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);
        return result;
    }

    private static OutboxMessage CreateMessage(string messageType, string payloadJson, string? correlationId = null, string? dedupKey = null) =>
        OutboxMessage.Create(messageType, payloadJson, headersJson: null, correlationId: correlationId, dedupKey: dedupKey);

    [OutboxEvent("test.outbox.success")]
    private sealed record SuccessEvent(Guid Id) : IOutboxEvent;

    [OutboxEvent("test.outbox.fail")]
    private sealed record FailEvent(Guid Id) : IOutboxEvent;

    [OutboxEvent("test.outbox.context")]
    private sealed record ContextEvent(Guid Id) : IOutboxEvent;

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

    private sealed class TestOutboxQueue : IOutboxQueue
    {
        private readonly IReadOnlyList<OutboxMessage> _batch;
        private bool _returned;

        public TestOutboxQueue(IReadOnlyList<OutboxMessage> batch)
        {
            _batch = batch;
        }

        public int ClaimCount { get; private set; }
        public TaskCompletionSource<OutboxMessage>? ProcessedSignal { get; set; }
        public TaskCompletionSource<(OutboxMessage Message, Exception Exception, DateTimeOffset NextAttemptOn)>? FailedSignal { get; set; }
        public TaskCompletionSource<(OutboxMessage Message, Exception Exception)>? DeadSignal { get; set; }

        public void Enqueue(IOutboxEvent @event, string? dedupKey = null, IReadOnlyDictionary<string, string>? headers = null)
        {
            throw new NotSupportedException("Test outbox queue does not support enqueue.");
        }

        public Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(int batchSize, TimeSpan lockDuration, CancellationToken cancellationToken)
        {
            ClaimCount++;
            if (_returned || _batch.Count == 0)
            {
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(Array.Empty<OutboxMessage>());
            }

            _returned = true;
            var lockId = Guid.NewGuid().ToString("N");
            var lockedUntil = DateTimeOffset.UtcNow.Add(lockDuration);

            foreach (var message in _batch)
            {
                message.MarkProcessing(lockId, lockedUntil);
            }

            return Task.FromResult(_batch);
        }

        public Task MarkProcessedAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            message.MarkProcessed();
            ProcessedSignal?.TrySetResult(message);
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(OutboxMessage message, Exception exception, DateTimeOffset nextAttemptOn, CancellationToken cancellationToken)
        {
            message.MarkFailed(exception.ToString(), nextAttemptOn);
            FailedSignal?.TrySetResult((message, exception, nextAttemptOn));
            return Task.CompletedTask;
        }

        public Task MarkDeadAsync(OutboxMessage message, Exception exception, CancellationToken cancellationToken)
        {
            message.MarkDead(exception.ToString());
            DeadSignal?.TrySetResult((message, exception));
            return Task.CompletedTask;
        }
    }
}
