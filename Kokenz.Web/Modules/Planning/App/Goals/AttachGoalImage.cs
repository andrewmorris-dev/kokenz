using FluentValidation;
using Kokenz.Web.Platform.Core.Identity;
using PlanningDb = Kokenz.Web.Modules.Planning.Data.IModuleDb;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.App.Goals;

internal class AttachGoalImage : Kokenz.Web.Shared.Planning.Goals.AttachGoalImage
{
    internal sealed record Command(Guid GoalId, Guid MediaAssetId) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPut("/api/planning/goals/{goalId:guid}/image", async (HandlerInvoker handler, Guid goalId, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Command, Response>(
                        new Command(goalId, request.MediaAssetId),
                        cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<AttachGoalImage>()
                .WithTags(nameof(Goals))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    internal sealed class Handler(PlanningDb db) : IHandler<Command, Response>
    {
        public async Task<Response> Execute(Command request, CancellationToken cancellationToken)
        {
            var goal = await db.Goals
                .SingleOrDefaultAsync(candidate => candidate.Id == request.GoalId, cancellationToken);

            if (goal is null)
            {
                throw new ArgumentException($"Goal '{request.GoalId}' was not found.", nameof(request.GoalId));
            }

            // Media asset existence is validated by the gateway before invoking this handler.
            goal.AttachImage(request.MediaAssetId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(goal.Id, request.MediaAssetId);
        }
    }

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(request => request.GoalId)
                .NotEmpty();

            RuleFor(request => request.MediaAssetId)
                .NotEmpty();
        }
    }
}


