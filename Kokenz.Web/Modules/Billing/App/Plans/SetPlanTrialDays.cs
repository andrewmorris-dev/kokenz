using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

/// <summary>
/// Updates the number of trial days for a plan.
/// </summary>
/// <remarks>
/// This is an admin-only operation. Trial days are only supported for subscription plans; one-time plans must have
/// a trial duration of zero.
/// </remarks>
internal class SetPlanTrialDays : Kokenz.Web.Shared.Billing.Plans.SetPlanTrialDays
{
    /// <summary>
    /// API endpoint for setting plan trial days.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/trial-days", async (
                    HandlerInvoker handler,
                    Guid planId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planId, request.TrialDays),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<SetPlanTrialDays>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that validates the plan type and persists the trial-days change.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Applies the requested trial-days value and saves it.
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

            if (plan.Type == PlanType.OneTime && request.TrialDays > 0)
            {
                throw new InvalidTrialDaysException(request.PlanId, request.TrialDays);
            }

            plan.SetTrialDays(request.TrialDays);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(plan.Id);
        }
    }

    /// <summary>
    /// Validates inputs for setting plan trial days.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanId)
                .NotEmpty();

            RuleFor(request => request.TrialDays)
                .GreaterThanOrEqualTo(0);
        }
    }
}


