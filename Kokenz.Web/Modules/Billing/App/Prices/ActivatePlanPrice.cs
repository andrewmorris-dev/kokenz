using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Prices;

/// <summary>
/// Activates a plan price so it can be offered for purchase.
/// </summary>
/// <remarks>
/// This is an admin-only operation. Activating a provider-backed price can trigger downstream integrations
/// (for example syncing the provider catalog active state).
/// </remarks>
internal class ActivatePlanPrice : Kokenz.Web.Shared.Billing.Prices.ActivatePlanPrice
{
    /// <summary>
    /// API endpoint for activating a plan price.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/prices/{planPriceId:guid}/activate", async (
                    HandlerInvoker handler,
                    Guid planPriceId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(planPriceId), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<ActivatePlanPrice>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that activates the plan price and records the operator for auditing.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Activates the plan price and persists the change.
        /// </summary>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var price = await db.PlanPrices
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanPriceId, cancellationToken);

            if (price is null || price.DeletedOn is not null)
            {
                throw new PlanPriceNotFoundException(request.PlanPriceId);
            }

            var userId = RequireUserId();

            price.Activate(userId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(price.Id, price.InactivatedOn is null);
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
    /// Validates inputs for activating a plan price.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanPriceId)
                .NotEmpty();
        }
    }
}


