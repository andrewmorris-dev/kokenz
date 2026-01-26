using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Planning.Goals.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Platform.Core.Outbox;

[Collection("Seeder")]
public sealed class OutboxQueueTests
{
    private readonly TestFixture _fixture;

    public OutboxQueueTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ClaimBatchSkipsLockedAndFutureMessages()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        await ClearOutboxAsync(db);

        var now = DateTimeOffset.UtcNow;
        var due = CreateMessage("Test.Outbox.Due", nextAttemptOn: now.AddMinutes(-1));
        var future = CreateMessage("Test.Outbox.Future", nextAttemptOn: now.AddMinutes(5));
        var expired = CreateMessage("Test.Outbox.Expired", nextAttemptOn: now.AddMinutes(-1));
        var locked = CreateMessage("Test.Outbox.Locked", nextAttemptOn: now.AddMinutes(-1));

        db.OutboxMessages.AddRange(due, future, expired, locked);
        SetProcessing(db, expired, now.AddMinutes(-1), "old-lock");
        SetProcessing(db, locked, now.AddMinutes(10), "hold-lock");

        await db.SaveChangesAsync();

        try
        {
            var batch = await queue.ClaimBatchAsync(10, TimeSpan.FromSeconds(30), CancellationToken.None);
            var ids = batch.Select(x => x.Id).ToHashSet();

            ids.ShouldContain(due.Id);
            ids.ShouldContain(expired.Id);
            ids.ShouldNotContain(future.Id);
            ids.ShouldNotContain(locked.Id);

            var expiredUpdated = batch.Single(x => x.Id == expired.Id);
            expiredUpdated.AttemptCount.ShouldBe(1);
            expiredUpdated.LockId.ShouldNotBe("old-lock");
            expiredUpdated.UnlockedOn.ShouldNotBeNull();

            var dueUpdated = batch.Single(x => x.Id == due.Id);
            dueUpdated.AttemptCount.ShouldBe(1);
            dueUpdated.LockId.ShouldNotBeNull();
        }
        finally
        {
            db.OutboxMessages.RemoveRange(due, future, expired, locked);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ClaimBatchFiltersByMessageType()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        await ClearOutboxAsync(db);

        var now = DateTimeOffset.UtcNow;
        var match = CreateMessage("Test.Outbox.Match", nextAttemptOn: now.AddMinutes(-1));
        var other = CreateMessage("Test.Outbox.Other", nextAttemptOn: now.AddMinutes(-1));

        db.OutboxMessages.AddRange(match, other);
        await db.SaveChangesAsync();

        try
        {
            var batch = await queue.ClaimBatchAsync(
                10,
                TimeSpan.FromSeconds(30),
                new[] { "Test.Outbox.Match" },
                CancellationToken.None);
            var ids = batch.Select(x => x.Id).ToHashSet();

            ids.ShouldContain(match.Id);
            ids.ShouldNotContain(other.Id);

            var otherStored = await db.OutboxMessages.AsNoTracking().SingleAsync(x => x.Id == other.Id);
            otherStored.Status.ShouldBe(OutboxStatus.Pending);
        }
        finally
        {
            db.OutboxMessages.RemoveRange(match, other);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ClaimBatchDoesNotReturnSameMessageAcrossConcurrentCalls()
    {
        using var setupScope = _fixture.Services.CreateScope();
        var setupDb = setupScope.ServiceProvider.GetRequiredService<AppDb>();

        await ClearOutboxAsync(setupDb);

        var message = CreateMessage("Test.Outbox.Concurrent", nextAttemptOn: DateTimeOffset.UtcNow.AddMinutes(-1));
        setupDb.OutboxMessages.Add(message);
        await setupDb.SaveChangesAsync();

        try
        {
            using var scope1 = _fixture.Services.CreateScope();
            using var scope2 = _fixture.Services.CreateScope();
            var queue1 = scope1.ServiceProvider.GetRequiredService<IOutboxQueue>();
            var queue2 = scope2.ServiceProvider.GetRequiredService<IOutboxQueue>();

            var task1 = queue1.ClaimBatchAsync(1, TimeSpan.FromSeconds(30), CancellationToken.None);
            var task2 = queue2.ClaimBatchAsync(1, TimeSpan.FromSeconds(30), CancellationToken.None);

            var result1 = await task1;
            var result2 = await task2;

            (result1.Count + result2.Count).ShouldBe(1);
        }
        finally
        {
            setupDb.OutboxMessages.Remove(message);
            await setupDb.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task MarkProcessedDoesNotUpdateWhenLockIdMismatch()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        var message = CreateMessage("Test.Outbox.Processed", nextAttemptOn: DateTimeOffset.UtcNow.AddMinutes(-1));
        db.OutboxMessages.Add(message);
        SetProcessing(db, message, DateTimeOffset.UtcNow.AddMinutes(5), "lock-1");
        await db.SaveChangesAsync();

        try
        {
            db.Entry(message).Property(x => x.LockId).CurrentValue = "lock-2";
            await queue.MarkProcessedAsync(message, CancellationToken.None);

            var stored = await db.OutboxMessages.AsNoTracking().SingleAsync(x => x.Id == message.Id);
            stored.Status.ShouldBe(OutboxStatus.Processing);
            stored.LockId.ShouldBe("lock-1");
        }
        finally
        {
            db.OutboxMessages.Remove(message);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task MarkFailedDoesNotUpdateWhenLockIdMismatch()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        var message = CreateMessage("Test.Outbox.Failed", nextAttemptOn: DateTimeOffset.UtcNow.AddMinutes(-1));
        db.OutboxMessages.Add(message);
        SetProcessing(db, message, DateTimeOffset.UtcNow.AddMinutes(5), "lock-1");
        await db.SaveChangesAsync();

        try
        {
            db.Entry(message).Property(x => x.LockId).CurrentValue = "lock-2";
            await queue.MarkFailedAsync(message, new InvalidOperationException("boom"), DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);

            var stored = await db.OutboxMessages.AsNoTracking().SingleAsync(x => x.Id == message.Id);
            stored.Status.ShouldBe(OutboxStatus.Processing);
            stored.LockId.ShouldBe("lock-1");
        }
        finally
        {
            db.OutboxMessages.Remove(message);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task MarkDeadDoesNotUpdateWhenLockIdMismatch()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        var message = CreateMessage("Test.Outbox.Dead", nextAttemptOn: DateTimeOffset.UtcNow.AddMinutes(-1));
        db.OutboxMessages.Add(message);
        SetProcessing(db, message, DateTimeOffset.UtcNow.AddMinutes(5), "lock-1");
        await db.SaveChangesAsync();

        try
        {
            db.Entry(message).Property(x => x.LockId).CurrentValue = "lock-2";
            await queue.MarkDeadAsync(message, new InvalidOperationException("boom"), CancellationToken.None);

            var stored = await db.OutboxMessages.AsNoTracking().SingleAsync(x => x.Id == message.Id);
            stored.Status.ShouldBe(OutboxStatus.Processing);
            stored.LockId.ShouldBe("lock-1");
        }
        finally
        {
            db.OutboxMessages.Remove(message);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task DedupKeyMustBeUnique()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var dedupKey = $"dedup-{Guid.NewGuid():N}";
        var first = CreateMessage("Test.Outbox.Dedup", dedupKey: dedupKey);
        var second = CreateMessage("Test.Outbox.Dedup", dedupKey: dedupKey);

        db.OutboxMessages.AddRange(first, second);

        await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync());

        db.ChangeTracker.Clear();

        var leftovers = await db.OutboxMessages
            .Where(x => x.DedupKey == dedupKey)
            .ToListAsync();
        if (leftovers.Count > 0)
        {
            db.OutboxMessages.RemoveRange(leftovers);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task EnqueuePersistsHeadersAndMessageType()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        var goalId = Guid.NewGuid();
        var eventWithHeaders = new GoalCreated(goalId, "Test", DateTimeOffset.UtcNow);
        var eventWithoutHeaders = new GoalCreated(Guid.NewGuid(), "Test2", DateTimeOffset.UtcNow);

        var dedupWithHeaders = $"dedup-{Guid.NewGuid():N}";
        var dedupWithoutHeaders = $"dedup-{Guid.NewGuid():N}";

        queue.Enqueue(eventWithHeaders, dedupWithHeaders, new Dictionary<string, string> { ["source"] = "test" });
        queue.Enqueue(eventWithoutHeaders, dedupWithoutHeaders);

        await db.SaveChangesAsync();

        try
        {
            var withHeaders = await db.OutboxMessages.AsNoTracking()
                .SingleAsync(x => x.DedupKey == dedupWithHeaders);
            var withoutHeaders = await db.OutboxMessages.AsNoTracking()
                .SingleAsync(x => x.DedupKey == dedupWithoutHeaders);

            withHeaders.MessageType.ShouldBe(OutboxEventName.Resolve(typeof(GoalCreated)));
            withHeaders.HeadersJson.ShouldNotBeNull();
            withHeaders.HeadersJson!.ShouldContain("source");
            withoutHeaders.HeadersJson.ShouldBeNull();
        }
        finally
        {
            var messages = await db.OutboxMessages
                .Where(x => x.DedupKey == dedupWithHeaders || x.DedupKey == dedupWithoutHeaders)
                .ToListAsync();
            if (messages.Count > 0)
            {
                db.OutboxMessages.RemoveRange(messages);
                await db.SaveChangesAsync();
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task EnqueueSkipsDuplicateDedupKeyInSameContext()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();

        var dedupKey = $"dedup-{Guid.NewGuid():N}";
        var first = new GoalCreated(Guid.NewGuid(), "First", DateTimeOffset.UtcNow);
        var second = new GoalCreated(Guid.NewGuid(), "Second", DateTimeOffset.UtcNow);

        queue.Enqueue(first, dedupKey);
        queue.Enqueue(second, dedupKey);

        await db.SaveChangesAsync();

        try
        {
            var count = await db.OutboxMessages.AsNoTracking()
                .CountAsync(x => x.DedupKey == dedupKey);
            count.ShouldBe(1);
        }
        finally
        {
            var messages = await db.OutboxMessages
                .Where(x => x.DedupKey == dedupKey)
                .ToListAsync();
            if (messages.Count > 0)
            {
                db.OutboxMessages.RemoveRange(messages);
                await db.SaveChangesAsync();
            }
        }
    }

    private static OutboxMessage CreateMessage(string messageType, string payloadJson = "{}", DateTimeOffset? nextAttemptOn = null, string? dedupKey = null) =>
        OutboxMessage.Create(messageType, payloadJson, headersJson: null, correlationId: null, dedupKey: dedupKey, nextAttemptOn: nextAttemptOn);

    private static Task ClearOutboxAsync(AppDb db) =>
        db.OutboxMessages.ExecuteDeleteAsync();

    private static void SetProcessing(AppDb db, OutboxMessage message, DateTimeOffset unlockedOn, string lockId)
    {
        var entry = db.Entry(message);
        entry.Property(x => x.Status).CurrentValue = OutboxStatus.Processing;
        entry.Property(x => x.UnlockedOn).CurrentValue = unlockedOn;
        entry.Property(x => x.LockId).CurrentValue = lockId;
    }
}
