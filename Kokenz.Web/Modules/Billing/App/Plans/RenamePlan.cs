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
/// Renames an existing billing plan.
/// </summary>
/// <remarks>
/// This is an admin-only operation. Soft-deleted plans are treated as not found.
/// </remarks>
internal class RenamePlan : Kokenz.Web.Shared.Billing.Plans.RenamePlan
{
    /// <summary>
    /// API endpoint for renaming a plan.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/rename", async (
                    HandlerInvoker handler,
                    Guid planId,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planId, request.DisplayName),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<RenamePlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    /// <summary>
    /// Handler that loads the plan and applies the new display name.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Renames the plan and persists the change.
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

            plan.Rename(request.DisplayName);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(plan.Id);
        }
    }

    /// <summary>
    /// Validates inputs for renaming a plan.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.PlanId)
                .NotEmpty();

            RuleFor(request => request.DisplayName)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(Plan.Rules.DisplayNameMaxLength);
        }
    }
}


