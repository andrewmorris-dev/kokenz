using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

/// <summary>
/// Creates a billing plan (subscription or one-time) and optionally marks it as the default plan.
/// </summary>
/// <remarks>
/// This is an admin-only use case. The plan <c>Key</c> is treated as a stable identifier and is validated for
/// uniqueness even across soft-deleted plans (query filters are ignored for the uniqueness check).
/// </remarks>
internal class CreatePlan : Kokenz.Web.Shared.Billing.Plans.CreatePlan
{
    /// <summary>
    /// API endpoint for creating a plan.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Created($"/api/billing/plans/{response.PlanId:N}", response);
                })
                .WithModuleName<CreatePlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that persists a new <see cref="Plan"/> and records any default-plan changes.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates and saves the plan.
        /// </summary>
        /// <remarks>
        /// If <see cref="Request.IsDefault"/> is set, any existing default plan is cleared and a
        /// <see cref="DefaultPlanChanged"/> domain event is raised for integration.
        /// </remarks>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var planType = ParsePlanType(request.Type);
            var trimmedKey = request.Key.Trim();

            if (await db.Plans.IgnoreQueryFilters().AnyAsync(plan => plan.Key == trimmedKey, cancellationToken))
            {
                throw new PlanKeyAlreadyExistsException(trimmedKey);
            }

            var plan = Plan.Create(trimmedKey, request.DisplayName, planType, request.TrialDays, request.IsDefault);

            if (request.IsDefault)
            {
                var defaults = await db.Plans.IgnoreQueryFilters()
                    .Where(plan => plan.IsDefault)
                    .ToListAsync(cancellationToken);

                var previousDefaultId = defaults.Count > 0 ? defaults[0].Id : (Guid?)null;

                foreach (var existing in defaults)
                {
                    existing.MarkDefault(false);
                }

                plan.AddEvent(new DefaultPlanChanged(previousDefaultId, plan.Id));
            }

            db.Plans.Add(plan);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(plan.Id);
        }

        private static PlanType ParsePlanType(string type)
        {
            if (Enum.TryParse<PlanType>(type, true, out var parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"Unknown plan type '{type}'.", nameof(type));
        }
    }

    /// <summary>
    /// Validates inputs for plan creation.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.Key)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Plan.Rules.KeyMaxLength);

            RuleFor(request => request.DisplayName)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Plan.Rules.DisplayNameMaxLength);

            RuleFor(request => request.Type)
                .NotEmpty()
                .Must(value => Enum.TryParse<PlanType>(value, true, out _))
                .WithMessage("Plan type is invalid.");

            RuleFor(request => request.TrialDays)
                .GreaterThanOrEqualTo(0);

            RuleFor(request => request)
                .Must(request => TrialDaysValid(request.Type, request.TrialDays))
                .WithMessage("Trial days are only supported for subscription plans.");
        }

        private static bool TrialDaysValid(string type, int trialDays)
        {
            if (!Enum.TryParse<PlanType>(type, true, out var parsed))
            {
                return true;
            }

            return parsed != PlanType.OneTime || trialDays == 0;
        }
    }
}


