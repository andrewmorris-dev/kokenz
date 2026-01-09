using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Integration.Platform.Core.Outbox;

[Collection("Seeder")]
public sealed class OutboxRetentionTests
{
    private readonly TestFixture _fixture;

    public OutboxRetentionTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RetentionRemovesExpiredProcessedAndDeadMessages()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<OutboxRetentionProcessor>>();

        var now = DateTimeOffset.UtcNow;
        var processedOld = CreateMessage("Test.Retention.ProcessedOld");
        var processedRecent = CreateMessage("Test.Retention.ProcessedRecent");
        var deadOld = CreateMessage("Test.Retention.DeadOld");
        var deadRecent = CreateMessage("Test.Retention.DeadRecent");
        var pending = CreateMessage("Test.Retention.Pending");

        db.OutboxMessages.AddRange(processedOld, processedRecent, deadOld, deadRecent, pending);
        await db.SaveChangesAsync();

        SetProcessed(db, processedOld, now.AddDays(-10));
        SetProcessed(db, processedRecent, now.AddDays(-1));
        SetDead(db, deadOld, now.AddDays(-10));
        SetDead(db, deadRecent, now.AddDays(-1));
        await db.SaveChangesAsync();

        var ids = new[] { processedOld.Id, processedRecent.Id, deadOld.Id, deadRecent.Id, pending.Id };

        try
        {
            var processor = new OutboxRetentionProcessor(
                db,
                Options.Create(new OutboxRetentionOptions
                {
                    Enabled = true,
                    ProcessedRetentionDays = 7,
                    DeadRetentionDays = 7,
                    BatchSize = 10,
                    MaxBatchesPerRun = 5
                }),
                logger);

            var result = await processor.ExecuteAsync(CancellationToken.None);

            result.ProcessedDeleted.ShouldBe(1);
            result.DeadDeleted.ShouldBe(1);

            var remainingIds = await db.OutboxMessages.AsNoTracking()
                .Where(x => ids.Contains(x.Id))
                .Select(x => x.Id)
                .ToListAsync();

            remainingIds.ShouldContain(processedRecent.Id);
            remainingIds.ShouldContain(deadRecent.Id);
            remainingIds.ShouldContain(pending.Id);
            remainingIds.ShouldNotContain(processedOld.Id);
            remainingIds.ShouldNotContain(deadOld.Id);
        }
        finally
        {
            var leftovers = await db.OutboxMessages
                .Where(x => ids.Contains(x.Id))
                .ToListAsync();
            if (leftovers.Count > 0)
            {
                db.OutboxMessages.RemoveRange(leftovers);
                await db.SaveChangesAsync();
            }
        }
    }

    private static OutboxMessage CreateMessage(string messageType, string payloadJson = "{}") =>
        OutboxMessage.Create(messageType, payloadJson, headersJson: null, correlationId: null, dedupKey: null);

    private static void SetProcessed(AppDb db, OutboxMessage message, DateTimeOffset processedOn)
    {
        var entry = db.Entry(message);
        entry.Property(x => x.Status).CurrentValue = OutboxStatus.Processed;
        entry.Property(x => x.ProcessedOn).CurrentValue = processedOn;
        entry.Property(x => x.LastModifiedOn).CurrentValue = processedOn;
        entry.Property(x => x.LockId).CurrentValue = null;
        entry.Property(x => x.UnlockedOn).CurrentValue = null;
    }

    private static void SetDead(AppDb db, OutboxMessage message, DateTimeOffset deadOn)
    {
        var entry = db.Entry(message);
        entry.Property(x => x.Status).CurrentValue = OutboxStatus.Dead;
        entry.Property(x => x.LastModifiedOn).CurrentValue = deadOn;
        entry.Property(x => x.ProcessedOn).CurrentValue = null;
        entry.Property(x => x.LockId).CurrentValue = null;
        entry.Property(x => x.UnlockedOn).CurrentValue = null;
    }
}
