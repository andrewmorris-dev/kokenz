using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

/// <summary>
/// Marks a plan as the default plan used by plan listings and purchase flows.
/// </summary>
/// <remarks>
/// This is an admin-only operation. The target plan must be active. The operation is idempotent when the plan is
/// already the default.
/// </remarks>
internal class SetDefaultPlan : Kokenz.Web.Shared.Billing.Plans.SetDefaultPlan
{
    /// <summary>
    /// API endpoint for setting the default plan.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/default", async (
                    HandlerInvoker handler,
                    Guid planId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planId),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<SetDefaultPlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that ensures only one plan is marked as default and emits a default-changed event.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Sets the specified plan as default, clearing any previous default.
        /// </summary>
        /// <remarks>
        /// Updates are performed within a transaction to avoid ending up with zero or multiple defaults if a
        /// persistence step fails mid-operation.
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

            if (plan.InactivatedOn is not null)
            {
                throw new PlanMustBeActiveToSetDefaultException(request.PlanId);
            }

            if (plan.IsDefault)
            {
                return new Response(plan.Id);
            }

            var defaults = await db.Plans.IgnoreQueryFilters()
                .Where(candidate => candidate.IsDefault && candidate.Id != plan.Id)
                .ToListAsync(cancellationToken);

            var previousDefaultId = defaults.Count > 0 ? defaults[0].Id : (Guid?)null;

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            foreach (var existing in defaults)
            {
                existing.MarkDefault(false);
            }

            if (defaults.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
            }

            plan.MarkDefault(true);
            plan.AddEvent(new DefaultPlanChanged(previousDefaultId, plan.Id));

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new Response(plan.Id);
        }
    }

    /// <summary>
    /// Validates inputs for setting the default plan.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanId)
                .NotEmpty();
        }
    }
}


