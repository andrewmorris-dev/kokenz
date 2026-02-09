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
/// Creates a promotion associated with a plan for a given channel.
/// </summary>
/// <remarks>
/// Promotions are display copy that can be shown alongside pricing (label + note) and can be constrained to a
/// start/end window. This is an admin-only operation.
/// </remarks>
internal class CreatePromotion : Kokenz.Web.Shared.Billing.Promotions.CreatePromotion
{
    /// <summary>
    /// API endpoint for creating a promotion for a plan.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/promotions", async (
                    HandlerInvoker handler,
                    Guid planId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planId, request.Channel, request.Label, request.Note, request.StartsOn, request.EndsOn),
                        cancellationToken);

                    return Results.Created($"/api/billing/promotions/{response.PromotionId:N}", response);
                })
                .WithModuleName<CreatePromotion>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that validates the plan and persists the new <see cref="Promotion"/>.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates and saves the promotion.
        /// </summary>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanId, cancellationToken);

            if (plan is null || plan.DeletedOn is not null)
            {
                throw new PlanNotFoundException(request.PlanId);
            }

            var channel = ParseChannel(request.Channel);

            var promotion = Promotion.Create(
                plan.Id,
                channel,
                request.Label,
                request.Note,
                request.StartsOn,
                request.EndsOn);

            db.Promotions.Add(promotion);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(promotion.Id);
        }

        private static PlanChannel ParseChannel(string channel)
        {
            if (Enum.TryParse<PlanChannel>(channel, true, out var parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"Unknown channel '{channel}'.", nameof(channel));
        }
    }

    /// <summary>
    /// Validates inputs for creating a promotion.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanId)
                .NotEmpty();

            RuleFor(request => request.Channel)
                .NotEmpty()
                .Must(value => Enum.TryParse<PlanChannel>(value, true, out _))
                .WithMessage("Plan channel is invalid.");

            RuleFor(request => request.Label)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Promotion.Rules.LabelMaxLength);

            RuleFor(request => request.Note)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Promotion.Rules.NoteMaxLength);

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


