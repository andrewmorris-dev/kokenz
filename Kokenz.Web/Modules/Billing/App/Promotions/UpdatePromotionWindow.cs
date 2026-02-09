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
/// Updates the start/end window that controls when a promotion is active.
/// </summary>
/// <remarks>
/// This is an admin-only operation. The window controls visibility of the promotion but does not change pricing.
/// </remarks>
internal class UpdatePromotionWindow : Kokenz.Web.Shared.Billing.Promotions.UpdatePromotionWindow
{
    /// <summary>
    /// API endpoint for updating a promotion window.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/promotions/{promotionId:guid}/window", async (
                    HandlerInvoker handler,
                    Guid promotionId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(promotionId, request.StartsOn, request.EndsOn),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<UpdatePromotionWindow>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that updates the promotion window and persists the change.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Updates the promotion start/end dates and saves them.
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

            promotion.UpdateWindow(request.StartsOn, request.EndsOn);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(promotion.Id);
        }
    }

    /// <summary>
    /// Validates inputs for updating a promotion window.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PromotionId)
                .NotEmpty();

            RuleFor(request => request)
                .Must(request => DateRangeValid(request.StartsOn, request.EndsOn))
                .WithMessage("StartsOn must be earlier than EndsOn.");
        }

        private static bool DateRangeValid(DateTimeOffset? startsOn, DateTimeOffset? endsOn)
        {
            if (startsOn.HasValue && endsOn.HasValue && startsOn > endsOn)
            {
                return false;
            }

            return true;
        }
    }
}


