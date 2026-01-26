using Kokenz.Web.Platform.Core.Outbox;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Platform.Core.Outbox;

public sealed class OutboxWorkerTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DisabledWorkerDoesNotInvokeProcessor()
    {
        var processor = new TestOutboxProcessor();
        var worker = BuildWorker(processor, new OutboxWorkerOptions { Enabled = false });

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        processor.CallCount.ShouldBe(0);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task EnabledWorkerInvokesProcessor()
    {
        var processor = new TestOutboxProcessor { Signal = new TaskCompletionSource<int>() };
        var worker = BuildWorker(processor, new OutboxWorkerOptions { PollSeconds = 1 });

        await worker.StartAsync(CancellationToken.None);
        await processor.Signal.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await worker.StopAsync(CancellationToken.None);

        processor.CallCount.ShouldBeGreaterThan(0);
    }

    private static OutboxWorker BuildWorker(IOutboxProcessor processor, OutboxWorkerOptions options)
    {
        var logger = LoggerFactory.Create(builder => { }).CreateLogger<OutboxWorker>();
        return new OutboxWorker(processor, Options.Create(options), logger, new OutboxWorkerHeartbeat());
    }

    private sealed class TestOutboxProcessor : IOutboxProcessor
    {
        public int CallCount { get; private set; }
        public TaskCompletionSource<int>? Signal { get; set; }

        public Task<int> ProcessBatchAsync(int batchSize, TimeSpan lockDuration, CancellationToken cancellationToken) =>
            ProcessBatchAsync(batchSize, lockDuration, messageTypes: null, cancellationToken);

        public Task<int> ProcessBatchAsync(
            int batchSize,
            TimeSpan lockDuration,
            IReadOnlyCollection<string>? messageTypes,
            CancellationToken cancellationToken)
        {
            CallCount++;
            Signal?.TrySetResult(CallCount);
            return Task.FromResult(0);
        }
    }
}
