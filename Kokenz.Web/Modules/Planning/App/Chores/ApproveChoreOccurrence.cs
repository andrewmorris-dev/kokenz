using FluentValidation;
using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal sealed class ApproveChoreOccurrence : Kokenz.Web.Shared.Planning.Chores.ApproveChoreOccurrence
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(string? Reason);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/planning/chores/occurrences/{occurrenceId:guid}/approve", async (
                    HandlerInvoker handler,
                    Guid occurrenceId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(occurrenceId, body.Reason),
                        cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<ApproveChoreOccurrence>()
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
            var actorProfileId = RequireProfileId();

            var occurrence = await db.ChoreOccurrences
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == request.OccurrenceId
                                 && candidate.HouseholdId == householdId,
                    cancellationToken);

            if (occurrence is null)
            {
                throw new ApiProblemException(
                    StatusCodes.Status404NotFound,
                    "Chore occurrence not found.",
                    $"Occurrence '{request.OccurrenceId:D}' was not found.",
                    code: "chore_occurrence_not_found");
            }

            if (occurrence.Status != ChoreOccurrenceStatus.PendingApproval)
            {
                throw new ApiProblemException(
                    StatusCodes.Status409Conflict,
                    "Chore occurrence is not pending approval.",
                    "Only chore occurrences pending approval can be approved.",
                    code: "chore_occurrence_not_pending_approval");
            }

            var now = DateTimeOffset.UtcNow;
            occurrence.Approve(actorProfileId, now, request.Reason);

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

            When(request => request.Reason is not null, () =>
            {
                RuleFor(request => request.Reason)
                    .MaximumLength(ChoreOccurrence.Rules.DecisionReasonMaxLength);
            });
        }
    }
}

