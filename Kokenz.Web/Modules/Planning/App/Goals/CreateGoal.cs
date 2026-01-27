using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Planning.Data;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;

namespace Kokenz.Web.Modules.Planning.App.Goals;

internal class CreateGoal : Kokenz.Web.Shared.Planning.Goals.CreateGoal
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/planning/goals", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
            {
                var response = await handler.Execute<Request, Response>(request, cancellationToken);
                return Results.Ok(response);
            })
            .WithModuleName<CreateGoal>()
            .WithTags(nameof(Goals))
            .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
    
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor) : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var goal = Goal.Create(request.Name);
            
            db.Goals.Add(goal);
            
            await db.SaveChangesAsync(cancellationToken);
            
            var response = new Response(goal.Id);

            return response;
        }
    }
    
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.Name)
                .NotEmpty()
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .MaximumLength(Goal.Rules.NameMaxLength);
        }
    }
}


