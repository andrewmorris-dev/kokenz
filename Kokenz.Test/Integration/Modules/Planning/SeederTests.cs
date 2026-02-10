using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Planning;

[Collection("Seeder")]
public sealed class SeederTests
{
    private readonly TestFixture _fixture;

    public SeederTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SeedsPlanningGoal()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var goal = await db.Goals.AsNoTracking()
            .FirstOrDefaultAsync(goal => goal.Name == "Plan the first family goal");

        goal.ShouldNotBeNull();
        goal!.Id.ShouldNotBe(Guid.Empty);
        goal.HouseholdId.ShouldNotBe(Guid.Empty);
        goal.CreatedByProfileId.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CanSeedTestGoalOnDemand()
    {
        await _fixture.SeedAsync<PlanningTestSeeder>();

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var goal = await db.Goals.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Name == PlanningTestSeeder.SeedGoalName);

        goal.ShouldNotBeNull();
    }

    private sealed class PlanningTestSeeder : ISeeder
    {
        public const string SeedGoalName = "Test: Planning stub goal";

        public async Task Execute(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var db = serviceProvider.GetRequiredService<AppDb>();

            if (await db.Goals.AnyAsync(goal => goal.Name == SeedGoalName, cancellationToken))
            {
                return;
            }

            db.Goals.Add(Goal.Create(
                SeedGoalName,
                tokenCost: 0,
                redemptionRequiresApproval: true,
                householdId: Guid.CreateVersion7(),
                createdByProfileId: Guid.CreateVersion7()));
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
