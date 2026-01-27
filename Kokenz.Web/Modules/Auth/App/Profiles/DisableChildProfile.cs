using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class DisableChildProfile : Kokenz.Web.Shared.Auth.Profiles.DisableChildProfile
{
    internal enum Outcome
    {
        Updated,
        NotFound,
        WrongType
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/{profileId:guid}/disable",
                    async (HandlerInvoker handler, Guid profileId, CancellationToken cancellationToken) =>
                    {
                        var result = await handler.Execute<Request, Result>(
                            new Request(profileId),
                            cancellationToken);

                        if (result.Outcome == Outcome.NotFound)
                        {
                            return Results.NotFound();
                        }

                        if (result.Outcome == Outcome.WrongType)
                        {
                            return Results.BadRequest(new { error = "Only child profiles can be disabled." });
                        }

                        return Results.Ok(result.Response);
                    })
                .WithModuleName<DisableChildProfile>()
                .WithTags("Auth")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var profile = await db.Profiles
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(
                    candidate => candidate.UserId == userId && candidate.Id == request.ProfileId,
                    cancellationToken);

            if (profile is null || profile.DeletedOn is not null)
            {
                return new Result(Outcome.NotFound);
            }

            if (profile.Type != ProfileType.Child)
            {
                return new Result(Outcome.WrongType);
            }

            profile.Deactivate(userId);
            await db.SaveChangesAsync(cancellationToken);

            return new Result(Outcome.Updated, new Response(profile.Id, false));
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
            RuleFor(request => request.ProfileId)
                .NotEmpty();
        }
    }
}


