using System.Text.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedGoalCreated = Kokenz.Web.Shared.Planning.Goals.Events.GoalCreated;

namespace Kokenz.Test.Integration.Platform.Core.Outbox;

[Collection("Seeder")]
public sealed class OutboxTests
{
    private readonly TestFixture _fixture;

    public OutboxTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SaveChangesEnqueuesGoalCreatedIntegrationEvent()
    {
        var goalName = $"Test: Outbox {Guid.NewGuid():N}";

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var goal = Goal.Create(
            goalName,
            tokenCost: 0,
            redemptionRequiresApproval: true,
            householdId: Guid.CreateVersion7(),
            createdByProfileId: Guid.CreateVersion7());
        db.Goals.Add(goal);

        await db.SaveChangesAsync();

        var messages = await db.OutboxMessages
            .AsNoTracking()
            .Where(x => x.MessageType == OutboxEventName.Resolve(typeof(SharedGoalCreated)))
            .ToListAsync();

        messages.ShouldNotBeEmpty();

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        OutboxMessage? match = null;
        SharedGoalCreated? integrationEvent = null;

        foreach (var message in messages)
        {
            var deserialized = JsonSerializer.Deserialize<SharedGoalCreated>(message.PayloadJson, jsonOptions);
            if (deserialized is null || deserialized.GoalId != goal.Id)
            {
                continue;
            }

            match = message;
            integrationEvent = deserialized;
            break;
        }

        match.ShouldNotBeNull();
        integrationEvent.ShouldNotBeNull();
        integrationEvent!.GoalId.ShouldBe(goal.Id);
        integrationEvent.Name.ShouldBe(goalName);
        integrationEvent.OccurredOn.ShouldNotBe(default);

        (match!.Status is OutboxStatus.Pending or OutboxStatus.Processed).ShouldBeTrue();
    }
}
