using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

internal class DeactivatePlan : Kokenz.Web.Shared.Billing.Plans.DeactivatePlan
{
    public sealed class Endpoint : IEndpointRegistrar 
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/deactivate", async (
                    HandlerInvoker handler,
                    Guid planId,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(planId),
                        cancellationToken);

                    return Results.Ok(response);
                })
                .WithModuleName<DeactivatePlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanId, cancellationToken);

            if (plan is null || plan.DeletedOn is not null)
            {
                throw new PlanNotFoundException(request.PlanId);
            }

            if (plan.IsDefault)
            {
                throw new DefaultPlanCannotBeDeactivatedException(request.PlanId);
            }

            var userId = RequireUserId();

            plan.Deactivate(userId);
            plan.MarkDefault(false);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(plan.Id, false);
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
            RuleFor(request => request.PlanId)
                .NotEmpty();
        }
    }
}


