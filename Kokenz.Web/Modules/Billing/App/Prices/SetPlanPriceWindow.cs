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

internal class SetPlanPriceWindow : Kokenz.Web.Shared.Billing.Prices.SetPlanPriceWindow
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/prices/{planPriceId:guid}/window", async (
                    HandlerInvoker handler,
                    Guid planPriceId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planPriceId, request.StartsOn, request.EndsOn),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<SetPlanPriceWindow>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var price = await db.PlanPrices
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanPriceId, cancellationToken);

            if (price is null || price.DeletedOn is not null)
            {
                throw new PlanPriceNotFoundException(request.PlanPriceId);
            }

            if (await HasOverlappingPriceAsync(
                    price.PlanId,
                    price.Interval,
                    price.Channel,
                    price.Currency,
                    request.StartsOn,
                    request.EndsOn,
                    price.Id,
                    cancellationToken))
            {
                throw new PriceWindowOverlapException(
                    price.PlanId,
                    price.Interval.ToString().ToLowerInvariant(),
                    price.Channel.ToString().ToLowerInvariant(),
                    price.Currency);
            }

            price.UpdateDates(request.StartsOn, request.EndsOn);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(price.Id);
        }

        private Task<bool> HasOverlappingPriceAsync(
            Guid planId,
            PlanInterval interval,
            PlanChannel channel,
            string currency,
            DateTimeOffset? startsOn,
            DateTimeOffset? endsOn,
            Guid excludeId,
            CancellationToken cancellationToken)
        {
            var query = db.PlanPrices
                .Where(price =>
                    price.PlanId == planId &&
                    price.Interval == interval &&
                    price.Channel == channel &&
                    price.Currency == currency &&
                    price.Id != excludeId);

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

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanPriceId)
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


