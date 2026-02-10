using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal sealed class GetChoreAssignments : Kokenz.Web.Shared.Planning.Chores.GetChoreAssignments
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/planning/chores/assignments", async (
                    HandlerInvoker handler,
                    Guid? childProfileId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(childProfileId), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetChoreAssignments>()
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

            var query = db.ChoreAssignments.AsNoTracking()
                .Where(x => x.HouseholdId == householdId);

            if (request.ChildProfileId is { } childProfileId && childProfileId != Guid.Empty)
            {
                query = query.Where(x => x.ChildProfileId == childProfileId);
            }

            var rows = await query
                .OrderBy(x => x.Name)
                .ToListAsync(cancellationToken);

            var items = rows
                .Select(x => new Kokenz.Web.Shared.Planning.Chores.ChoreAssignmentItem(
                    x.Id,
                    x.ChildProfileId,
                    x.Name,
                    x.TokenAmount,
                    x.RequiresApproval,
                    ChoreMapping.ToRecurrenceUnitValue(x.RecurrenceUnit),
                    x.RecurrenceInterval,
                    ChoreMapping.ToWeekdayValues(x.Weekdays),
                    x.FirstDueAtUtc,
                    x.OpensBeforeDueMinutes,
                    x.ClosesAfterDueMinutes,
                    x.EndsOnUtc))
                .ToList();

            return new Response(items);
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

