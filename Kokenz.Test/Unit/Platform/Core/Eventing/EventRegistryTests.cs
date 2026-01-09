using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Platform.Core.Eventing;

public sealed class EventRegistryTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void RegistersAndResolvesOutboxEventNames()
    {
        var logger = LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>();
        var registry = new EventRegistry(logger);
        var eventType = typeof(TestOutboxEvent);
        var eventName = OutboxEventName.Resolve(eventType);
        var fullName = eventType.FullName ?? eventType.Name;
        var alias = "test.outbox.event.v1";

        registry.InitializeFromAssemblies([eventType.Assembly]);

        registry.TryResolve(eventName, out var resolved).ShouldBeTrue();
        resolved.ShouldBe(eventType);
        registry.TryResolve(fullName, out var resolvedFull).ShouldBeTrue();
        resolvedFull.ShouldBe(eventType);
        registry.TryResolve(alias, out var resolvedAlias).ShouldBeTrue();
        resolvedAlias.ShouldBe(eventType);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void ThrowsWhenStableNameIsMissingInEnforcedAssembly()
    {
        var logger = LoggerFactory.Create(builder => { }).CreateLogger<EventRegistry>();
        var options = Options.Create(new OutboxEventRegistryOptions
        {
            RequireAttribute = true,
            EnforceAssemblyPrefixes = new[] { typeof(UnstableOutboxEvent).Assembly.GetName().Name! }
        });
        var registry = new EventRegistry(logger, options);

        Should.Throw<InvalidOperationException>(() => registry.InitializeFromAssemblies([typeof(UnstableOutboxEvent).Assembly]));
    }

    [OutboxEvent("test.outbox.event", "test.outbox.event.v1")]
    private sealed record TestOutboxEvent(Guid Id) : IOutboxEvent;

    private sealed record UnstableOutboxEvent(Guid Id) : IOutboxEvent;
}
