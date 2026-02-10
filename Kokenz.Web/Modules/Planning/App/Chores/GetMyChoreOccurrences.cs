using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal sealed class GetMyChoreOccurrences : Kokenz.Web.Shared.Planning.Chores.GetMyChoreOccurrences
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/planning/chores/occurrences/me", async (
                    HandlerInvoker handler,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(take ?? 50), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetMyChoreOccurrences>()
                .WithTags(nameof(Planning))
                .RequireAuthorization(IdentityPolicyNames.ChildProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        private const int WindowLookbackDays = 7;
        private const int WindowForwardDays = 30;

        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var childProfileId = RequireProfileId();

            var take = request.Take <= 0 ? 50 : request.Take;

            var now = DateTimeOffset.UtcNow;
            var rangeStart = now.AddDays(-WindowLookbackDays);
            var rangeEnd = now.AddDays(WindowForwardDays);

            var assignments = await db.ChoreAssignments
                .Where(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId)
                .ToListAsync(cancellationToken);

            if (assignments.Count > 0)
            {
                var createdAny = false;

                foreach (var assignment in assignments)
                {
                    createdAny |= await EnsureOccurrencesAsync(assignment, rangeStart, rangeEnd, cancellationToken);
                }

                if (createdAny)
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
            }

            var rows = await db.ChoreOccurrences.AsNoTracking()
                .Where(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId)
                .Where(x => x.DueAtUtc >= rangeStart && x.DueAtUtc <= rangeEnd)
                .OrderBy(x => x.DueAtUtc)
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

        private async Task<bool> EnsureOccurrencesAsync(
            ChoreAssignment assignment,
            DateTimeOffset rangeStartUtc,
            DateTimeOffset rangeEndUtc,
            CancellationToken cancellationToken)
        {
            var dueTimes = assignment.EnumerateDueTimesUtc(rangeStartUtc, rangeEndUtc).ToList();
            if (dueTimes.Count == 0)
            {
                return false;
            }

            var existingDueTimes = await db.ChoreOccurrences.AsNoTracking()
                .Where(x => x.AssignmentId == assignment.Id)
                .Where(x => x.DueAtUtc >= rangeStartUtc && x.DueAtUtc <= rangeEndUtc)
                .Select(x => x.DueAtUtc)
                .ToListAsync(cancellationToken);

            var existing = new HashSet<DateTimeOffset>(existingDueTimes);

            var created = false;
            foreach (var dueAt in dueTimes)
            {
                if (existing.Contains(dueAt))
                {
                    continue;
                }

                db.ChoreOccurrences.Add(ChoreOccurrence.Create(
                    assignment.HouseholdId,
                    assignment.Id,
                    assignment.ChildProfileId,
                    assignment.Name,
                    assignment.TokenAmount,
                    assignment.RequiresApproval,
                    dueAt,
                    assignment.OpensBeforeDueMinutes,
                    assignment.ClosesAfterDueMinutes));

                created = true;
            }

            return created;
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }

        private Guid RequireProfileId()
        {
            if (Context.ProfileId is not { } profileId || profileId == Guid.Empty)
            {
                throw new InvalidOperationException("Active profile context is required.");
            }

            return profileId;
        }
    }
}

