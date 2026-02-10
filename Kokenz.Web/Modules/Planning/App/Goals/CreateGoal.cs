using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;

namespace Kokenz.Web.Modules.Planning.App.Goals;

/// <summary>
/// Planning module use case for creating a new <see cref="Goal"/>.
/// </summary>
/// <remarks>
/// Exposes a module API endpoint at <c>/api/planning/goals</c> and an in-process handler invoked via <see cref="HandlerInvoker"/>.
/// In typical app flows, the UI calls <c>IGoalService</c> and the Gateway invokes this handler.
/// </remarks>
internal class CreateGoal : Kokenz.Web.Shared.Planning.Goals.CreateGoal
{
    /// <summary>
    /// Registers the Planning module HTTP endpoint for creating goals.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/planning/goals</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/planning/goals", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
            {
                var response = await handler.Execute<Request, Response>(request, cancellationToken);
                return Results.Ok(response);
            })
            .WithModuleName<CreateGoal>()
            .WithTags(nameof(Goals))
            .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
    
    /// <summary>
    /// Creates and persists a new <see cref="Goal"/> in the Planning module.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="Goal.Create"/> to enforce invariants and raise the <c>GoalCreated</c> domain event.
    /// The created goal is associated with the active household and profile context resolved for the current request.
    /// </remarks>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor) : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates a goal and returns its identifier.
        /// </summary>
        /// <param name="request">The create request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The create response containing the new goal id.</returns>
        /// <exception cref="InvalidOperationException">Thrown when required household/profile context is not available.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var profileId = RequireProfileId();

            var goal = Goal.Create(
                request.Name,
                request.TokenCost,
                request.RedemptionRequiresApproval,
                householdId,
                profileId);
            
            db.Goals.Add(goal);
            
            await db.SaveChangesAsync(cancellationToken);
            
            var response = new Response(goal.Id);

            return response;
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
    
    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.Name)
                .NotEmpty()
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .MaximumLength(Goal.Rules.NameMaxLength);

            RuleFor(request => request.TokenCost)
                .GreaterThanOrEqualTo(0);
        }
    }
}


