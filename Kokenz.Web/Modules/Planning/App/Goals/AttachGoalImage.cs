using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using PlanningDb = Kokenz.Web.Modules.Planning.Data.IModuleDb;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Goals;

/// <summary>
/// Planning module use case for attaching an image to an existing goal.
/// </summary>
internal class AttachGoalImage : Kokenz.Web.Shared.Planning.Goals.AttachGoalImage
{
    /// <summary>
    /// In-process command for attaching an image to a goal.
    /// </summary>
    /// <param name="GoalId">The goal identifier.</param>
    /// <param name="MediaAssetId">The media asset identifier to attach as the goal image.</param>
    /// <remarks>
    /// This is used by the Gateway orchestration, which supplies the <c>GoalId</c> from the route and the <c>MediaAssetId</c>
    /// from the uploaded/validated media asset.
    /// </remarks>
    internal sealed record Command(Guid GoalId, Guid MediaAssetId) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Registers the Planning module HTTP endpoint for attaching goal images.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>PUT /api/planning/goals/{goalId}/image</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPut("/api/planning/goals/{goalId:guid}/image", async (HandlerInvoker handler, Guid goalId, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Command, Response>(
                        new Command(goalId, request.MediaAssetId),
                        cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<AttachGoalImage>()
                .WithTags(nameof(Goals))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    /// <summary>
    /// Attaches an image to an existing goal and persists the change.
    /// </summary>
    /// <remarks>
    /// The target goal is resolved within the active household context.
    /// </remarks>
    internal sealed class Handler(PlanningDb db, IHandlerContextAccessor accessor) : HandlerBase(accessor), IHandler<Command, Response>
    {
        /// <summary>
        /// Loads the goal, attaches the supplied image asset id, and saves changes.
        /// </summary>
        /// <param name="request">The attach command.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The response identifying the goal and the attached media asset.</returns>
        /// <exception cref="ArgumentException">Thrown when the goal cannot be found.</exception>
        /// <exception cref="InvalidOperationException">Thrown when required household context is not available.</exception>
        public async Task<Response> Execute(Command request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();

            var goal = await db.Goals
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == request.GoalId && candidate.HouseholdId == householdId,
                    cancellationToken);

            if (goal is null)
            {
                throw new ArgumentException($"Goal '{request.GoalId}' was not found.", nameof(request.GoalId));
            }

            // Media asset existence is validated by the gateway before invoking this handler.
            goal.AttachImage(request.MediaAssetId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(goal.Id, request.MediaAssetId);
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

    /// <summary>
    /// Validates an <see cref="Command"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(request => request.GoalId)
                .NotEmpty();

            RuleFor(request => request.MediaAssetId)
                .NotEmpty();
        }
    }
}


