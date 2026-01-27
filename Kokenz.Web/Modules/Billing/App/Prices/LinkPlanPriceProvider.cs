using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Prices;

internal class LinkPlanPriceProvider : Kokenz.Web.Shared.Billing.Prices.LinkPlanPriceProvider
{
    internal enum Outcome
    {
        Updated,
        NotFound,
        InvalidProvider
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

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
                    var result = await handler.Execute<Request, Result>(
                        new Request(planPriceId, request.ProviderProductId, request.ProviderPriceId),
                        cancellationToken);

                    return result.Outcome switch
                    {
                        Outcome.Updated => Results.Ok(result.Response),
                        Outcome.NotFound => Results.NotFound(),
                        Outcome.InvalidProvider => Results.BadRequest(new { error = "Provider ids are invalid." }),
                        _ => Results.BadRequest()
                    };
                })
                .WithModuleName<LinkPlanPriceProvider>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var price = await db.PlanPrices
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanPriceId, cancellationToken);

            if (price is null || price.DeletedOn is not null)
            {
                return new Result(Outcome.NotFound);
            }

            if (price.Provider == PaymentProvider.None)
            {
                return new Result(Outcome.InvalidProvider);
            }

            if (price.Provider == PaymentProvider.Stripe && string.IsNullOrWhiteSpace(request.ProviderPriceId))
            {
                return new Result(Outcome.InvalidProvider);
            }

            price.UpdateProviderIds(request.ProviderProductId, request.ProviderPriceId);
            await db.SaveChangesAsync(cancellationToken);

            return new Result(Outcome.Updated, new Response(price.Id));
        }
    }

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


