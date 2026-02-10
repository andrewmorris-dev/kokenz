using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Goals;

/// <summary>
/// Planning module use case for loading a single goal by id.
/// </summary>
internal sealed class GetGoalById : Kokenz.Web.Shared.Planning.Goals.GetGoalById
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/planning/goals/{goalId:guid}", async (
                    HandlerInvoker handler,
                    Guid goalId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(goalId), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetGoalById>()
                .WithTags(nameof(Goals))
                .RequireAuthorization(IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();

            var goal = await db.Goals.AsNoTracking()
                .Where(candidate => candidate.Id == request.GoalId && candidate.HouseholdId == householdId)
                .Select(candidate => new GoalDetails(
                    candidate.Id,
                    candidate.Name,
                    candidate.ImageAssetId,
                    candidate.TokenCost,
                    candidate.RedemptionRequiresApproval))
                .SingleOrDefaultAsync(cancellationToken);

            if (goal is null)
            {
                throw new ApiProblemException(
                    StatusCodes.Status404NotFound,
                    "Goal not found.",
                    $"Goal '{request.GoalId:D}' was not found.",
                    code: "goal_not_found");
            }

            return new Response(goal);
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
