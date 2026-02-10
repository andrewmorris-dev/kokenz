using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Kokenz.Web.Modules.Planning.Data;

public sealed class Seeder : KokenzDbSeeder<Seeder, IModuleDb>
{
    protected override Task ApplyViews(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        => Task.CompletedTask;

    protected override async Task SeedData(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        if (await db.Goals.AnyAsync(cancellationToken))
        {
            return;
        }

        var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
        var goalName = environment.IsStaging()
            ? "Staging: Plan the first family goal"
            : "Plan the first family goal";

        // Seed with placeholder scope since module seeders cannot depend on Auth/Gateway to resolve households.
        db.Goals.Add(Goal.Create(
            goalName,
            tokenCost: 0,
            redemptionRequiresApproval: true,
            householdId: Guid.CreateVersion7(),
            createdByProfileId: Guid.CreateVersion7()));
    }
}
