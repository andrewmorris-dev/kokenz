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
    /// <summary>
    /// Registers the Planning module HTTP endpoint for listing goals.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>GET /api/planning/goals</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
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
        /// <summary>
        /// Lists goals for the active household context.
        /// </summary>
        /// <param name="request">The list request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The response containing goal items.</returns>
        /// <exception cref="InvalidOperationException">Thrown when required household context is not available.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();

            var goals = await db.Goals.AsNoTracking()
                .Where(goal => goal.HouseholdId == householdId)
                .OrderBy(goal => goal.Name)
                .Select(goal => new GoalItem(
                    goal.Id,
                    goal.Name,
                    goal.ImageAssetId,
                    goal.TokenCost,
                    goal.RedemptionRequiresApproval))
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
