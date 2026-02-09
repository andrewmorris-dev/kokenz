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
/// Creates a plan price (an offer) for a billing plan.
/// </summary>
/// <remarks>
/// This is an admin-only operation. Prices are constrained so that offers for the same plan/interval/channel/currency
/// do not have overlapping availability windows.
/// </remarks>
internal class CreatePlanPrice : Kokenz.Web.Shared.Billing.Prices.CreatePlanPrice
{
    /// <summary>
    /// API endpoint for creating a plan price for a plan.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/prices", async (
                    HandlerInvoker handler,
                    Guid planId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(
                            planId,
                            request.Interval,
                            request.Channel,
                            request.Currency,
                            request.AmountCents,
                            request.Provider,
                            request.ProviderProductId,
                            request.ProviderPriceId,
                            request.StartsOn,
                            request.EndsOn),
                        cancellationToken);

                    return Results.Created($"/api/billing/prices/{response.PlanPriceId:N}", response);
                })
                .WithModuleName<CreatePlanPrice>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that validates the request against plan rules and persists the new <see cref="PlanPrice"/>.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates and saves the plan price.
        /// </summary>
        /// <remarks>
        /// The handler normalizes currency codes to uppercase and prevents overlapping price windows for the same
        /// plan, interval, channel, and currency.
        /// </remarks>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanId, cancellationToken);

            if (plan is null || plan.DeletedOn is not null)
            {
                throw new PlanNotFoundException(request.PlanId);
            }

            var interval = ParseInterval(request.Interval);
            if (!IsIntervalValid(plan.Type, interval))
            {
                throw new InvalidPriceIntervalException(
                    plan.Id,
                    interval.ToString().ToLowerInvariant());
            }

            var channel = ParseChannel(request.Channel);
            var provider = ParseProvider(request.Provider);
            var currency = request.Currency.Trim().ToUpperInvariant();

            if (await HasOverlappingPriceAsync(
                    plan.Id,
                    interval,
                    channel,
                    currency,
                    request.StartsOn,
                    request.EndsOn,
                    null,
                    cancellationToken))
            {
                throw new PriceWindowOverlapException(
                    plan.Id,
                    interval.ToString().ToLowerInvariant(),
                    channel.ToString().ToLowerInvariant(),
                    currency);
            }

            var price = PlanPrice.Create(
                plan.Id,
                interval,
                channel,
                currency,
                request.AmountCents,
                provider,
                request.ProviderProductId,
                request.ProviderPriceId,
                request.StartsOn,
                request.EndsOn);

            db.PlanPrices.Add(price);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(price.Id);
        }

        private static bool IsIntervalValid(PlanType planType, PlanInterval interval)
        {
            return planType switch
            {
                PlanType.Subscription => interval is PlanInterval.Free or PlanInterval.Monthly or PlanInterval.Annual,
                PlanType.OneTime => interval == PlanInterval.OneTime,
                _ => false
            };
        }

        private static PlanInterval ParseInterval(string interval)
        {
            if (Enum.TryParse<PlanInterval>(interval, true, out var parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"Unknown interval '{interval}'.", nameof(interval));
        }

        private static PlanChannel ParseChannel(string channel)
        {
            if (Enum.TryParse<PlanChannel>(channel, true, out var parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"Unknown channel '{channel}'.", nameof(channel));
        }

        private static PaymentProvider ParseProvider(string provider)
        {
            if (Enum.TryParse<PaymentProvider>(provider, true, out var parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"Unknown provider '{provider}'.", nameof(provider));
        }

        private Task<bool> HasOverlappingPriceAsync(
            Guid planId,
            PlanInterval interval,
            PlanChannel channel,
            string currency,
            DateTimeOffset? startsOn,
            DateTimeOffset? endsOn,
            Guid? excludeId,
            CancellationToken cancellationToken)
        {
            var query = db.PlanPrices
                .Where(price =>
                    price.PlanId == planId &&
                    price.Interval == interval &&
                    price.Channel == channel &&
                    price.Currency == currency);

            if (excludeId.HasValue)
            {
                query = query.Where(price => price.Id != excludeId.Value);
            }

            return HasOverlappingWindowAsync(query, startsOn, endsOn, cancellationToken);
        }

        private static async Task<bool> HasOverlappingWindowAsync(
            IQueryable<PlanPrice> query,
            DateTimeOffset? startsOn,
            DateTimeOffset? endsOn,
            CancellationToken cancellationToken)
        {
            var windows = await query
                .Select(price => new PriceWindow(price.StartsOn, price.EndsOn))
                .ToListAsync(cancellationToken);

            return windows.Any(window => PlanPrice.WindowsOverlap(startsOn, endsOn, window.StartsOn, window.EndsOn));
        }

        private sealed record PriceWindow(DateTimeOffset? StartsOn, DateTimeOffset? EndsOn);
    }

    /// <summary>
    /// Validates inputs for creating a plan price.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanId)
                .NotEmpty();

            RuleFor(request => request.Interval)
                .NotEmpty()
                .Must(value => Enum.TryParse<PlanInterval>(value, true, out _))
                .WithMessage("Plan interval is invalid.");

            RuleFor(request => request.Channel)
                .NotEmpty()
                .Must(value => Enum.TryParse<PlanChannel>(value, true, out _))
                .WithMessage("Plan channel is invalid.");

            RuleFor(request => request.Provider)
                .NotEmpty()
                .Must(value => Enum.TryParse<PaymentProvider>(value, true, out _))
                .WithMessage("Payment provider is invalid.");

            RuleFor(request => request.Currency)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .Length(PlanPrice.Rules.CurrencyLength);

            RuleFor(request => request.AmountCents)
                .GreaterThanOrEqualTo(0);

            RuleFor(request => request.ProviderProductId)
                .MaximumLength(PlanPrice.Rules.ProviderIdMaxLength);

            RuleFor(request => request.ProviderPriceId)
                .MaximumLength(PlanPrice.Rules.ProviderIdMaxLength);

            RuleFor(request => request)
                .Must(request => DateRangeValid(request.StartsOn, request.EndsOn))
                .WithMessage("StartsOn must be earlier than EndsOn.");

            RuleFor(request => request)
                .Must(request => PriceProviderValid(request.Provider, request.AmountCents))
                .WithMessage("Provider is required for non-free prices.");

            RuleFor(request => request)
                .Must(request => ProviderIdsValid(request.Provider, request.ProviderProductId, request.ProviderPriceId))
                .WithMessage("Provider ids are invalid.");
        }

        private static bool DateRangeValid(DateTimeOffset? startsOn, DateTimeOffset? endsOn)
        {
            if (startsOn.HasValue && endsOn.HasValue && startsOn > endsOn)
            {
                return false;
            }

            return true;
        }

        private static bool PriceProviderValid(string provider, int amountCents)
        {
            if (!Enum.TryParse<PaymentProvider>(provider, true, out var parsed))
            {
                return true;
            }

            return parsed != PaymentProvider.None || amountCents == 0;
        }

        private static bool ProviderIdsValid(string provider, string? providerProductId, string? providerPriceId)
        {
            if (!Enum.TryParse<PaymentProvider>(provider, true, out var parsed))
            {
                return true;
            }

            if (parsed == PaymentProvider.None)
            {
                return string.IsNullOrWhiteSpace(providerProductId) && string.IsNullOrWhiteSpace(providerPriceId);
            }

            return true;
        }
    }
}


