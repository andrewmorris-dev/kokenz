using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Goals;

/// <summary>
/// Planning module use case for listing goals for the active household.
/// </summary>
internal class GetGoals : Kokenz.Web.Shared.Planning.Goals.GetGoals
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/planning/goals", async (HandlerInvoker handler, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetGoals>()
                .WithTags(nameof(Goals))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();

            var goals = await db.Goals.AsNoTracking()
                .Where(goal => goal.HouseholdId == householdId)
                .OrderBy(goal => goal.Name)
                .Select(goal => new GoalItem(goal.Id, goal.Name, goal.ImageAssetId))
                .ToListAsync(cancellationToken);

            return new Response(goals);
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }
    }
}

