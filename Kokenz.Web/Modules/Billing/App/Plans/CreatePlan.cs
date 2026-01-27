using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

internal class CreatePlan : Kokenz.Web.Shared.Billing.Plans.CreatePlan
{
    internal enum Outcome
    {
        Created,
        AlreadyExists
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var result = await handler.Execute<Request, Result>(request, cancellationToken);

                    return result.Outcome switch
                    {
                        Outcome.Created => Results.Created($"/api/billing/plans/{result.Response!.PlanId:N}", result.Response),
                        Outcome.AlreadyExists => Results.Conflict(new { error = "Plan key already exists." }),
                        _ => Results.BadRequest()
                    };
                })
                .WithModuleName<CreatePlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var planType = ParsePlanType(request.Type);
            var trimmedKey = request.Key.Trim();

            if (await db.Plans.IgnoreQueryFilters().AnyAsync(plan => plan.Key == trimmedKey, cancellationToken))
            {
                return new Result(Outcome.AlreadyExists);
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

            return new Result(Outcome.Created, new Response(plan.Id));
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


