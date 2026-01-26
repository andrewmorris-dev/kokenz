using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Unit.Platform.Core.Data;

public sealed class KokenzDbDomainEventTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SaveChangesFailsAndKeepsEventsWhenHandlerThrows()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IHandlerContextAccessor, HandlerContextAccessor>();
        services.AddScoped<IEventHandler<TestDomainEvent>, ThrowingHandler>();
        services.AddScoped<IEventDispatcher, EventDispatcher>();
        services.AddDbContext<TestDbContext>(options =>
            options.UseInMemoryDatabase($"kokenz-test-{Guid.NewGuid():N}"));

        await using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();

        var aggregate = TestAggregate.Create("boom");
        db.Aggregates.Add(aggregate);

        await Should.ThrowAsync<InvalidOperationException>(() => db.SaveChangesAsync());

        aggregate.Events.Count.ShouldBe(1);

        using var verifyScope = provider.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<TestDbContext>();
        (await verifyDb.Aggregates.AnyAsync()).ShouldBeFalse();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SaveChangesClearsEventsAfterSuccessfulCommit()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IHandlerContextAccessor, HandlerContextAccessor>();
        services.AddScoped<IEventHandler<TestDomainEvent>, NoopHandler>();
        services.AddScoped<IEventDispatcher, EventDispatcher>();
        services.AddDbContext<TestDbContext>(options =>
            options.UseInMemoryDatabase($"kokenz-test-{Guid.NewGuid():N}"));

        await using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();

        var aggregate = TestAggregate.Create("ok");
        db.Aggregates.Add(aggregate);

        await db.SaveChangesAsync();

        aggregate.Events.Count.ShouldBe(0);
        (await db.Aggregates.AnyAsync()).ShouldBeTrue();
    }

    private sealed class ThrowingHandler : IEventHandler<TestDomainEvent>
    {
        public Task Handle(TestDomainEvent @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("boom");
    }

    private sealed class NoopHandler : IEventHandler<TestDomainEvent>
    {
        public Task Handle(TestDomainEvent @event, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options, IHandlerContextAccessor accessor)
        : KokenzDb<IdentityUser<Guid>, IdentityRole<Guid>>(options, accessor)
    {
        public DbSet<TestAggregate> Aggregates => Set<TestAggregate>();

        protected override void KokenzOnModelCreating(ModelBuilder builder)
        {
            builder.Entity<TestAggregate>(entity =>
            {
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Name).IsRequired();
            });
        }

        protected override void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
        }
    }

    private sealed class TestAggregate : Entity<Guid>
    {
        public string Name { get; private set; } = string.Empty;

        public static TestAggregate Create(string name)
        {
            var aggregate = new TestAggregate
            {
                Id = Guid.NewGuid(),
                Name = name
            };

            aggregate.AddEvent(new TestDomainEvent(aggregate.Id));
            return aggregate;
        }
    }

    private sealed record TestDomainEvent(Guid Id) : Event;
}
