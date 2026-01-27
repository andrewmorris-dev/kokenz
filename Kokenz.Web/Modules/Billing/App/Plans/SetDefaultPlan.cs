using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

internal class SetDefaultPlan : Kokenz.Web.Shared.Billing.Plans.SetDefaultPlan
{
    internal enum Outcome
    {
        Updated,
        NotFound,
        InvalidState
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/plans/{planId:guid}/default", async (
                    HandlerInvoker handler,
                    Guid planId,
                    CancellationToken cancellationToken) =>
                {
                    var result = await handler.Execute<Request, Result>(
                        new Request(planId),
                        cancellationToken);

                    return result.Outcome switch
                    {
                        Outcome.Updated => Results.Ok(result.Response),
                        Outcome.NotFound => Results.NotFound(),
                        Outcome.InvalidState => Results.Conflict(new { error = "Plan must be active to be set as default." }),
                        _ => Results.BadRequest()
                    };
                })
                .WithModuleName<SetDefaultPlan>()
                .WithTags("Billing")
                .RequireAuthorization(IdentityPolicyNames.Admin);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanId, cancellationToken);

            if (plan is null || plan.DeletedOn is not null)
            {
                return new Result(Outcome.NotFound);
            }

            if (plan.InactivatedOn is not null)
            {
                return new Result(Outcome.InvalidState);
            }

            if (plan.IsDefault)
            {
                return new Result(Outcome.Updated, new Response(plan.Id));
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

            return new Result(Outcome.Updated, new Response(plan.Id));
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


