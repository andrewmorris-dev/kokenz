using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

/// <summary>
/// Billing module use case for activating a plan.
/// </summary>
internal class ActivatePlan : Kokenz.Web.Shared.Billing.Plans.ActivatePlan
{
    /// <summary>
    /// Registers the Billing module HTTP endpoint for activating plans.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/billing/plans/{planId}/activate</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// Requires admin authorization.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/activate", async (
                    HandlerInvoker handler,
                    Guid planId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(planId), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<ActivatePlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Activates a plan in the Billing module database.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Marks the specified plan as active.
        /// </summary>
        /// <param name="request">The activate request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The plan id and active state.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanId, cancellationToken);

            if (plan is null || plan.DeletedOn is not null)
            {
                throw new PlanNotFoundException(request.PlanId);
            }

            var userId = RequireUserId();

            plan.Activate(userId);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(plan.Id, plan.InactivatedOn is null);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }
    }

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanId)
                .NotEmpty();
        }
    }
}


