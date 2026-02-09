using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Promotions;

/// <summary>
/// Deactivates a promotion so it is no longer shown to users during plan selection.
/// </summary>
/// <remarks>
/// This is an admin-only operation. Deactivating a promotion does not change plan pricing; it affects what copy is
/// displayed alongside pricing.
/// </remarks>
internal class DeactivatePromotion : Kokenz.Web.Shared.Billing.Promotions.DeactivatePromotion
{
    /// <summary>
    /// API endpoint for deactivating a promotion.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/promotions/{promotionId:guid}/deactivate", async (
                    HandlerInvoker handler,
                    Guid promotionId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(promotionId),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<DeactivatePromotion>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that deactivates the promotion and records the operator for auditing.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Deactivates the promotion and persists the change.
        /// </summary>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var promotion = await db.Promotions
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PromotionId, cancellationToken);

            if (promotion is null || promotion.DeletedOn is not null)
            {
                throw new PromotionNotFoundException(request.PromotionId);
            }

            var userId = RequireUserId();

            promotion.Deactivate(userId);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(promotion.Id, false);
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
    /// Validates inputs for deactivating a promotion.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PromotionId)
                .NotEmpty();
        }
    }
}


