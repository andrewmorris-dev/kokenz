using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Billing.Entitlements;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Entitlements;

/// <summary>
/// Provisions an entitlement for a user from a free plan price without requiring checkout.
/// </summary>
/// <remarks>
/// This is intended for "free tier" flows where access is granted directly by the system. If the resolved plan
/// price is not free, the request is rejected with <see cref="ProvisionFreeEntitlementOutcome.NotFree"/>.
/// </remarks>
internal class ProvisionFreeEntitlement : Kokenz.Web.Shared.Billing.Entitlements.ProvisionFreeEntitlement
{
    /// <summary>
    /// Handler that resolves a plan price and, if it is free, creates an active entitlement.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Provisions a free entitlement when possible.
        /// </summary>
        /// <remarks>
        /// The operation is effectively idempotent for a given user and plan: if an active (or trial) entitlement
        /// already exists, the handler returns <see cref="ProvisionFreeEntitlementOutcome.AlreadyProvisioned"/>
        /// without creating a duplicate record.
        /// </remarks>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            if (request.UserId == Guid.Empty)
            {
                return new Response(ProvisionFreeEntitlementOutcome.InvalidRequest);
            }

            var resolution = await ResolvePriceAsync(request, cancellationToken);
            if (resolution.Price is null)
            {
                return new Response(resolution.Outcome);
            }

            if (!IsFreePrice(resolution.Price))
            {
                return new Response(ProvisionFreeEntitlementOutcome.NotFree);
            }

            var hasActiveEntitlement = await db.Entitlements.AnyAsync(
                entitlement => entitlement.UserId == request.UserId &&
                               entitlement.PlanId == resolution.Price.PlanId &&
                               (entitlement.Status == EntitlementStatus.Active ||
                                entitlement.Status == EntitlementStatus.Trial),
                cancellationToken);

            if (hasActiveEntitlement)
            {
                return new Response(ProvisionFreeEntitlementOutcome.AlreadyProvisioned);
            }

            var entitlement = Entitlement.Create(
                request.UserId,
                resolution.Price.PlanId,
                EntitlementStatus.Active,
                PaymentProvider.None,
                sourceId: null,
                effectiveOn: DateTimeOffset.UtcNow,
                expiresOn: null,
                isLifetime: false);

            db.Entitlements.Add(entitlement);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(ProvisionFreeEntitlementOutcome.Provisioned);
        }

        private async Task<PriceResolution> ResolvePriceAsync(Request request, CancellationToken cancellationToken)
        {
            if (request.PlanPriceId.HasValue)
            {
                var price = await db.PlanPrices
                    .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanPriceId.Value, cancellationToken);
                return new PriceResolution(price, ProvisionFreeEntitlementOutcome.PriceNotFound);
            }

            if (string.IsNullOrWhiteSpace(request.PlanKey))
            {
                return new PriceResolution(null, ProvisionFreeEntitlementOutcome.InvalidRequest);
            }

            var plan = await db.Plans
                .SingleOrDefaultAsync(candidate => candidate.Key == request.PlanKey, cancellationToken);

            if (plan is null)
            {
                return new PriceResolution(null, ProvisionFreeEntitlementOutcome.PlanNotFound);
            }

            var interval = ResolveInterval(request.PlanInterval);
            var now = DateTimeOffset.UtcNow;

            var priceResult = await db.PlanPrices
                .Where(price => price.PlanId == plan.Id && price.Interval == interval && price.Channel == PlanChannel.Web)
                .Where(price => (!price.StartsOn.HasValue || price.StartsOn.Value <= now) &&
                                (!price.EndsOn.HasValue || price.EndsOn.Value > now))
                .OrderByDescending(price => price.StartsOn)
                .FirstOrDefaultAsync(cancellationToken);

            return new PriceResolution(priceResult, ProvisionFreeEntitlementOutcome.PriceNotFound);
        }

        private static PlanInterval ResolveInterval(string? interval)
        {
            if (string.IsNullOrWhiteSpace(interval))
            {
                return PlanInterval.Free;
            }

            if (Enum.TryParse<PlanInterval>(interval, true, out var parsed))
            {
                return parsed;
            }

            var normalized = interval.Replace("-", string.Empty)
                .Replace("_", string.Empty)
                .ToLowerInvariant();

            return normalized == "onetime" ? PlanInterval.OneTime : PlanInterval.Free;
        }

        private static bool IsFreePrice(PlanPrice price)
            => price.Interval == PlanInterval.Free &&
               price.AmountCents == 0 &&
               price.Provider == PaymentProvider.None;

        private sealed record PriceResolution(PlanPrice? Price, ProvisionFreeEntitlementOutcome Outcome);
    }
}
