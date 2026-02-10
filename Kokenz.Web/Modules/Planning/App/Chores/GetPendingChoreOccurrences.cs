using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal sealed class GetPendingChoreOccurrences : Kokenz.Web.Shared.Planning.Chores.GetPendingChoreOccurrences
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/planning/chores/occurrences/pending", async (
                    HandlerInvoker handler,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(take ?? 50), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetPendingChoreOccurrences>()
                .WithTags(nameof(Planning))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();

            var take = request.Take <= 0 ? 50 : request.Take;

            var rows = await db.ChoreOccurrences.AsNoTracking()
                .Where(x => x.HouseholdId == householdId && x.Status == ChoreOccurrenceStatus.PendingApproval)
                .OrderBy(x => x.CompletedOnUtc ?? x.DueAtUtc)
                .Take(take)
                .Select(x => new
                {
                    x.Id,
                    x.AssignmentId,
                    x.ChildProfileId,
                    x.ChoreName,
                    x.TokenAmount,
                    x.RequiresApproval,
                    x.DueAtUtc,
                    x.OpensAtUtc,
                    x.ClosesAtUtc,
                    x.Status,
                    x.CompletedByProfileId,
                    x.CompletedOnUtc,
                    x.DecidedByProfileId,
                    x.DecidedOnUtc,
                    x.DecisionReason
                })
                .ToListAsync(cancellationToken);

            var occurrences = rows
                .Select(x => new Kokenz.Web.Shared.Planning.Chores.ChoreOccurrenceItem(
                    x.Id,
                    x.AssignmentId,
                    x.ChildProfileId,
                    x.ChoreName,
                    x.TokenAmount,
                    x.RequiresApproval,
                    x.DueAtUtc,
                    x.OpensAtUtc,
                    x.ClosesAtUtc,
                    ChoreMapping.ToStatusValue(x.Status),
                    x.CompletedByProfileId,
                    x.CompletedOnUtc,
                    x.DecidedByProfileId,
                    x.DecidedOnUtc,
                    x.DecisionReason))
                .ToList();

            return new Response(occurrences);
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

