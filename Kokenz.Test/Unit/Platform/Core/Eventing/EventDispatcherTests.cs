using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Platform.Core.Eventing;

public sealed class EventDispatcherTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DispatchSkipsWhenNoHandlersRegistered()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IEventDispatcher, EventDispatcher>();

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredService<IEventDispatcher>();

        var task = dispatcher.Dispatch([new TestEvent()], CancellationToken.None);
        await task;

        task.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DispatchStopsAfterHandlerThrows()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var recorder = new RecordingHandler();
        services.AddSingleton<IEventHandler<TestEvent>, ThrowingHandler>();
        services.AddSingleton<IEventHandler<TestEvent>>(recorder);
        services.AddSingleton<IEventDispatcher, EventDispatcher>();

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredService<IEventDispatcher>();

        await Should.ThrowAsync<InvalidOperationException>(() =>
            dispatcher.Dispatch([new TestEvent()], CancellationToken.None));
        recorder.Invoked.ShouldBeFalse();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DispatchContinuesForOutboxEventsWhenConfigured()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var recorder = new RecordingOutboxHandler();
        services.AddSingleton<IEventHandler<TestOutboxEvent>, ThrowingOutboxHandler>();
        services.AddSingleton<IEventHandler<TestOutboxEvent>>(recorder);
        services.AddSingleton<IOptions<EventDispatcherOptions>>(Options.Create(new EventDispatcherOptions
        {
            ContinueOnHandlerErrorForOutboxEvents = true
        }));
        services.AddSingleton<IEventDispatcher, EventDispatcher>();

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredService<IEventDispatcher>();

        await Should.ThrowAsync<InvalidOperationException>(() =>
            dispatcher.Dispatch([new TestOutboxEvent(Guid.NewGuid())], CancellationToken.None));

        recorder.Invoked.ShouldBeTrue();
    }

    private sealed record TestEvent : IEvent;

    [OutboxEvent("test.event.dispatcher")]
    private sealed record TestOutboxEvent(Guid Id) : IOutboxEvent;

    private sealed class ThrowingHandler : IEventHandler<TestEvent>
    {
        public Task Handle(TestEvent @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("boom");
    }

    private sealed class RecordingHandler : IEventHandler<TestEvent>
    {
        public bool Invoked { get; private set; }

        public Task Handle(TestEvent @event, CancellationToken cancellationToken)
        {
            Invoked = true;
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingOutboxHandler : IEventHandler<TestOutboxEvent>
    {
        public Task Handle(TestOutboxEvent @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("boom");
    }

    private sealed class RecordingOutboxHandler : IEventHandler<TestOutboxEvent>
    {
        public bool Invoked { get; private set; }

        public Task Handle(TestOutboxEvent @event, CancellationToken cancellationToken)
        {
            Invoked = true;
            return Task.CompletedTask;
        }
    }
}
