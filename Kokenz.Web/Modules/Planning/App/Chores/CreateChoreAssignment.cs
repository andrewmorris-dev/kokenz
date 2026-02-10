using FluentValidation;
using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal sealed class CreateChoreAssignment : Kokenz.Web.Shared.Planning.Chores.CreateChoreAssignment
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/planning/chores/assignments", async (
                    HandlerInvoker handler,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<CreateChoreAssignment>()
                .WithTags(nameof(Planning))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        private const int GenerationLookbackDays = 7;
        private const int GenerationForwardDays = 30;

        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var profileId = RequireProfileId();

            var recurrenceUnit = ChoreMapping.ParseRecurrenceUnit(request.RecurrenceUnit);
            var weekdays = ChoreMapping.ParseWeekdays(request.Weekdays);

            var firstDueAtUtc = request.FirstDueAtUtc.ToUniversalTime();
            var endsOnUtc = request.EndsOnUtc?.ToUniversalTime();

            var assignment = ChoreAssignment.Create(
                householdId,
                request.ChildProfileId,
                profileId,
                request.Name,
                request.TokenAmount,
                request.RequiresApproval,
                recurrenceUnit,
                request.RecurrenceInterval,
                weekdays,
                firstDueAtUtc,
                request.OpensBeforeDueMinutes,
                request.ClosesAfterDueMinutes,
                endsOnUtc);

            db.ChoreAssignments.Add(assignment);

            var now = DateTimeOffset.UtcNow;
            var rangeStart = now.AddDays(-GenerationLookbackDays);
            var rangeEnd = now.AddDays(GenerationForwardDays);

            foreach (var dueAt in assignment.EnumerateDueTimesUtc(rangeStart, rangeEnd))
            {
                var occurrence = ChoreOccurrence.Create(
                    householdId,
                    assignment.Id,
                    assignment.ChildProfileId,
                    assignment.Name,
                    assignment.TokenAmount,
                    assignment.RequiresApproval,
                    dueAt,
                    assignment.OpensBeforeDueMinutes,
                    assignment.ClosesAfterDueMinutes);

                db.ChoreOccurrences.Add(occurrence);
            }

            await db.SaveChangesAsync(cancellationToken);

            return new Response(assignment.Id);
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

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.ChildProfileId)
                .NotEmpty();

            RuleFor(request => request.Name)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(ChoreAssignment.Rules.NameMaxLength);

            RuleFor(request => request.TokenAmount)
                .GreaterThanOrEqualTo(0);

            RuleFor(request => request.RecurrenceUnit)
                .NotEmpty()
                .Must(value =>
                    string.Equals(value, Kokenz.Web.Shared.Planning.Chores.ChoreRecurrenceUnitValues.Daily, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, Kokenz.Web.Shared.Planning.Chores.ChoreRecurrenceUnitValues.Weekly, StringComparison.OrdinalIgnoreCase));

            RuleFor(request => request.RecurrenceInterval)
                .GreaterThan(0);

            RuleFor(request => request.OpensBeforeDueMinutes)
                .GreaterThanOrEqualTo(0);

            RuleFor(request => request.ClosesAfterDueMinutes)
                .GreaterThanOrEqualTo(0);

            When(request => request.EndsOnUtc is not null, () =>
            {
                RuleFor(request => request.EndsOnUtc)
                    .Must((request, value) => value is null || value.Value >= request.FirstDueAtUtc);
            });
        }
    }
}

