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

/// <summary>
/// Updates the user-visible label and note text for a promotion.
/// </summary>
/// <remarks>
/// This is an admin-only operation. It affects promotion display copy but does not change pricing.
/// </remarks>
internal class UpdatePromotionCopy : Kokenz.Web.Shared.Billing.Promotions.UpdatePromotionCopy
{
    /// <summary>
    /// API endpoint for updating promotion copy.
    /// </summary>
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

    /// <summary>
    /// Handler that applies updated promotion copy and persists the change.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Updates the promotion label/note and saves it.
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

            promotion.UpdateCopy(request.Label, request.Note);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(promotion.Id);
        }
    }

    /// <summary>
    /// Validates inputs for updating promotion copy.
    /// </summary>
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


