using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

/// <summary>
/// Returns plans along with their currently active prices and promotions.
/// </summary>
/// <remarks>
/// Used by UI and checkout flows to render purchasable options. Results can be filtered by an optional channel
/// (for example web vs mobile). Prices and promotions are filtered to those that are currently in effect based on
/// their start/end windows.
/// </remarks>
internal class GetPlans : Kokenz.Web.Shared.Billing.Plans.GetPlans
{
    /// <summary>
    /// API endpoint for listing plans.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/billing/plans", async (
                    HandlerInvoker handler,
                    [FromQuery] string? channel,
                    CancellationToken cancellationToken) =>
                {
                    if (!string.IsNullOrWhiteSpace(channel) && !Enum.TryParse<PlanChannel>(channel, true, out _))
                    {
                        return Results.BadRequest(new { error = "Plan channel is invalid." });
                    }

                    var response = await handler.Execute<Request, Response>(new Request(channel), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetPlans>()
                .WithTags("Billing");
        }
    }

    /// <summary>
    /// Handler that builds plan summaries including active, provider-ready prices and promotions.
    /// </summary>
    internal sealed class Handler(IModuleDbReadOnly db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Loads plans, then hydrates each plan with its active prices and promotions for the requested channel.
        /// </summary>
        /// <remarks>
        /// Provider-linked prices must be "complete" to be returned: non-provider prices are always included, and
        /// provider prices require provider identifiers (and for Stripe, both product and price ids).
        /// </remarks>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var channel = ParseChannel(request.Channel);
            var now = DateTimeOffset.UtcNow;

            var plans = await db.Plans
                .OrderByDescending(plan => plan.IsDefault)
                .ThenBy(plan => plan.DisplayName)
                .ToListAsync(cancellationToken);

            var planIds = plans.Select(plan => plan.Id).ToArray();

            var pricesQuery = db.PlanPrices
                .Where(price => planIds.Contains(price.PlanId));

            if (channel.HasValue)
            {
                pricesQuery = pricesQuery.Where(price => price.Channel == channel.Value);
            }

            pricesQuery = pricesQuery.Where(price =>
                (!price.StartsOn.HasValue || price.StartsOn.Value <= now) &&
                (!price.EndsOn.HasValue || price.EndsOn.Value > now));

            pricesQuery = pricesQuery.Where(price =>
                price.Provider == PaymentProvider.None ||
                (!string.IsNullOrEmpty(price.ProviderProductId) &&
                 (price.Provider != PaymentProvider.Stripe || !string.IsNullOrEmpty(price.ProviderPriceId))));

            var prices = await pricesQuery.ToListAsync(cancellationToken);

            var promotionsQuery = db.Promotions
                .Where(promotion => planIds.Contains(promotion.PlanId));

            if (channel.HasValue)
            {
                promotionsQuery = promotionsQuery.Where(promotion => promotion.Channel == channel.Value);
            }

            promotionsQuery = promotionsQuery.Where(promotion =>
                (!promotion.StartsOn.HasValue || promotion.StartsOn.Value <= now) &&
                (!promotion.EndsOn.HasValue || promotion.EndsOn.Value > now));

            var promotions = await promotionsQuery.ToListAsync(cancellationToken);

            var planSummaries = plans
                .Select(plan => new PlanSummary(
                    plan.Id,
                    plan.Key,
                    plan.DisplayName,
                    plan.Type.ToString().ToLowerInvariant(),
                    plan.TrialDays,
                    plan.IsDefault,
                    prices.Where(price => price.PlanId == plan.Id)
                        .Select(price => new PriceSummary(
                            price.Id,
                            price.Interval.ToString().ToLowerInvariant(),
                            price.Channel.ToString().ToLowerInvariant(),
                            price.Currency,
                            price.AmountCents,
                            price.Provider.ToString().ToLowerInvariant(),
                            price.StartsOn,
                            price.EndsOn))
                        .ToList(),
                    promotions.Where(promotion => promotion.PlanId == plan.Id)
                        .Select(promotion => new PromotionSummary(
                            promotion.Id,
                            promotion.Channel.ToString().ToLowerInvariant(),
                            promotion.Label,
                            promotion.Note,
                            promotion.StartsOn,
                            promotion.EndsOn))
                        .ToList()))
                .ToList();

            return new Response(planSummaries);
        }

        private static PlanChannel? ParseChannel(string? channel)
        {
            if (string.IsNullOrWhiteSpace(channel))
            {
                return null;
            }

            if (Enum.TryParse<PlanChannel>(channel, true, out var parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"Unknown channel '{channel}'.", nameof(channel));
        }

    }
}
