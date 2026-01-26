using System.Reflection;
using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Platform.Core.Outbox;

public sealed class OutboxHealthCheckTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DegradesWhenDeadCountExceedsThreshold()
    {
        await using var db = BuildDb();
        db.OutboxMessages.Add(CreateDeadMessage());
        db.OutboxMessages.Add(CreateDeadMessage());
        await db.SaveChangesAsync();

        var check = new OutboxHealthCheck(db, Options.Create(new OutboxHealthOptions
        {
            Enabled = true,
            MaxDeadCount = 1
        }));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Data["deadCount"].ShouldBe(2);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DegradesWhenDeadMessageOldestExceedsThreshold()
    {
        await using var db = BuildDb();
        var message = CreateDeadMessage();
        SetLastModified(message, DateTimeOffset.UtcNow.AddMinutes(-10));
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var check = new OutboxHealthCheck(db, Options.Create(new OutboxHealthOptions
        {
            Enabled = true,
            MaxDeadMinutes = 1
        }));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        result.Status.ShouldBe(HealthStatus.Degraded);
        ((int)result.Data["deadOldestMinutes"]).ShouldBeGreaterThan(1);
    }

    private static OutboxMessage CreateDeadMessage()
    {
        var message = OutboxMessage.Create("test.outbox.dead", "{}", headersJson: null, correlationId: null, dedupKey: null);
        message.MarkDead("boom");
        return message;
    }

    private static void SetLastModified(OutboxMessage message, DateTimeOffset value)
    {
        var property = typeof(OutboxMessage).GetProperty(
            "LastModifiedOn",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        property.ShouldNotBeNull();
        property.SetValue(message, value);
    }

    private static TestDbContext BuildDb()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase($"outbox-health-{Guid.NewGuid():N}")
            .Options;
        return new TestDbContext(options, new HandlerContextAccessor());
    }

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options, IHandlerContextAccessor accessor)
        : KokenzDb<IdentityUser<Guid>, IdentityRole<Guid>>(options, accessor)
    {
        protected override void KokenzOnModelCreating(ModelBuilder builder)
        {
        }

        protected override void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
        }
    }
}
