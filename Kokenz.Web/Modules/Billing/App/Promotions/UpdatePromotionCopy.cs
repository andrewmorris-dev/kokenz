using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Promotions;

internal class UpdatePromotionCopy : Kokenz.Web.Shared.Billing.Promotions.UpdatePromotionCopy
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/promotions/{promotionId:guid}/copy", async (
                    HandlerInvoker handler,
                    Guid promotionId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(promotionId, request.Label, request.Note),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<UpdatePromotionCopy>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var promotion = await db.Promotions
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PromotionId, cancellationToken);

            if (promotion is null || promotion.DeletedOn is not null)
            {
                throw new PromotionNotFoundException(request.PromotionId);
            }

            promotion.UpdateCopy(request.Label, request.Note);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(promotion.Id);
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PromotionId)
                .NotEmpty();

            RuleFor(request => request.Label)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Promotion.Rules.LabelMaxLength);

            RuleFor(request => request.Note)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Promotion.Rules.NoteMaxLength);
        }
    }
}


