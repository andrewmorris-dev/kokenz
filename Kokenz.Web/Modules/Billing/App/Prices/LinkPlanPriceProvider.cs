using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Prices;

/// <summary>
/// Links a plan price to payment-provider identifiers (product/price ids).
/// </summary>
/// <remarks>
/// This is an admin-only operation. Provider identifiers are only valid for provider-backed prices (not
/// <see cref="PaymentProvider.None"/>).
/// </remarks>
internal class LinkPlanPriceProvider : Kokenz.Web.Shared.Billing.Prices.LinkPlanPriceProvider
{
    /// <summary>
    /// API endpoint for linking provider identifiers to a plan price.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/prices/{planPriceId:guid}/provider", async (
                    HandlerInvoker handler,
                    Guid planPriceId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planPriceId, request.ProviderProductId, request.ProviderPriceId),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<LinkPlanPriceProvider>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that validates provider rules and updates the stored provider identifiers.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Updates the provider identifiers for the plan price and saves the change.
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

            if (price.Provider == PaymentProvider.None)
            {
                throw new ProviderIdsInvalidException(request.PlanPriceId);
            }

            if (price.Provider == PaymentProvider.Stripe && string.IsNullOrWhiteSpace(request.ProviderPriceId))
            {
                throw new ProviderIdsInvalidException(request.PlanPriceId);
            }

            price.UpdateProviderIds(request.ProviderProductId, request.ProviderPriceId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(price.Id);
        }
    }

    /// <summary>
    /// Validates inputs for linking provider identifiers.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanPriceId)
                .NotEmpty();

            RuleFor(request => request.ProviderProductId)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(PlanPrice.Rules.ProviderIdMaxLength);

            RuleFor(request => request.ProviderPriceId)
                .MaximumLength(PlanPrice.Rules.ProviderIdMaxLength);
        }
    }
}


