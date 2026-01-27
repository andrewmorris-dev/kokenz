using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Promotions;

internal class DeactivatePromotion : Kokenz.Web.Shared.Billing.Promotions.DeactivatePromotion
{
    internal enum Outcome
    {
        Updated,
        NotFound
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/promotions/{promotionId:guid}/deactivate", async (
                    HandlerInvoker handler,
                    Guid promotionId,
                    CancellationToken cancellationToken) =>
                {
                    var result = await handler.Execute<Request, Result>(
                        new Request(promotionId),
                        cancellationToken);

                    return result.Outcome switch
                    {
                        Outcome.Updated => Results.Ok(result.Response),
                        Outcome.NotFound => Results.NotFound(),
                        _ => Results.BadRequest()
                    };
                })
                .WithModuleName<DeactivatePromotion>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var promotion = await db.Promotions
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PromotionId, cancellationToken);

            if (promotion is null || promotion.DeletedOn is not null)
            {
                return new Result(Outcome.NotFound);
            }

            var userId = RequireUserId();

            promotion.Deactivate(userId);

            await db.SaveChangesAsync(cancellationToken);

            return new Result(Outcome.Updated, new Response(promotion.Id, false));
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

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PromotionId)
                .NotEmpty();
        }
    }
}


