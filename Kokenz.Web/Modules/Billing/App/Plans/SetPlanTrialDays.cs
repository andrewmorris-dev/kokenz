using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.App.Plans;

internal class SetPlanTrialDays : Kokenz.Web.Shared.Billing.Plans.SetPlanTrialDays
{
    internal enum Outcome
    {
        Updated,
        NotFound,
        InvalidTrial
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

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
                    var result = await handler.Execute<Request, Result>(
                        new Request(planId, request.TrialDays),
                        cancellationToken);

                    return result.Outcome switch
                    {
                        Outcome.Updated => Results.Ok(result.Response),
                        Outcome.NotFound => Results.NotFound(),
                        Outcome.InvalidTrial => Results.BadRequest(new { error = "Trial days are only supported for subscription plans." }),
                        _ => Results.BadRequest()
                    };
                })
                .WithModuleName<SetPlanTrialDays>()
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

            if (plan.Type == PlanType.OneTime && request.TrialDays > 0)
            {
                return new Result(Outcome.InvalidTrial);
            }

            plan.SetTrialDays(request.TrialDays);
            await db.SaveChangesAsync(cancellationToken);

            return new Result(Outcome.Updated, new Response(plan.Id));
        }
    }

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


