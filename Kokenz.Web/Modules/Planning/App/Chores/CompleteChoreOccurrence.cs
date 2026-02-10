using FluentValidation;
using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal sealed class CompleteChoreOccurrence : Kokenz.Web.Shared.Planning.Chores.CompleteChoreOccurrence
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/planning/chores/occurrences/{occurrenceId:guid}/complete", async (
                    HandlerInvoker handler,
                    Guid occurrenceId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(occurrenceId), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<CompleteChoreOccurrence>()
                .WithTags(nameof(Planning))
                .RequireAuthorization(IdentityPolicyNames.ChildProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var childProfileId = RequireProfileId();

            var occurrence = await db.ChoreOccurrences
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == request.OccurrenceId
                                 && candidate.HouseholdId == householdId
                                 && candidate.ChildProfileId == childProfileId,
                    cancellationToken);

            if (occurrence is null)
            {
                throw new ApiProblemException(
                    StatusCodes.Status404NotFound,
                    "Chore occurrence not found.",
                    $"Occurrence '{request.OccurrenceId:D}' was not found.",
                    code: "chore_occurrence_not_found");
            }

            var now = DateTimeOffset.UtcNow;

            if (occurrence.Status != ChoreOccurrenceStatus.Pending)
            {
                throw new ApiProblemException(
                    StatusCodes.Status409Conflict,
                    "Chore occurrence is not pending.",
                    "Only pending chore occurrences can be completed.",
                    code: "chore_occurrence_not_pending");
            }

            if (now < occurrence.OpensAtUtc)
            {
                throw new ApiProblemException(
                    StatusCodes.Status409Conflict,
                    "Chore window is not open.",
                    "This chore cannot be completed before the window opens.",
                    code: "chore_window_not_open");
            }

            if (now > occurrence.ClosesAtUtc)
            {
                throw new ApiProblemException(
                    StatusCodes.Status409Conflict,
                    "Chore window has closed.",
                    "This chore cannot be completed after the window closes.",
                    code: "chore_window_closed");
            }

            occurrence.MarkCompleted(childProfileId, now);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(MapOccurrence(occurrence));
        }

        private static Kokenz.Web.Shared.Planning.Chores.ChoreOccurrenceItem MapOccurrence(ChoreOccurrence occurrence)
            => new(
                occurrence.Id,
                occurrence.AssignmentId,
                occurrence.ChildProfileId,
                occurrence.ChoreName,
                occurrence.TokenAmount,
                occurrence.RequiresApproval,
                occurrence.DueAtUtc,
                occurrence.OpensAtUtc,
                occurrence.ClosesAtUtc,
                ChoreMapping.ToStatusValue(occurrence.Status),
                occurrence.CompletedByProfileId,
                occurrence.CompletedOnUtc,
                occurrence.DecidedByProfileId,
                occurrence.DecidedOnUtc,
                occurrence.DecisionReason);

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

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.OccurrenceId)
                .NotEmpty();
        }
    }
}

