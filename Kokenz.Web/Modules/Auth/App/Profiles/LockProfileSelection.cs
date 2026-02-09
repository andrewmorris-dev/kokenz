using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class LockProfileSelection : Kokenz.Web.Shared.Auth.Profiles.LockProfileSelection
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/lock",
                    async (HandlerInvoker handler, CancellationToken cancellationToken) =>
                    {
                        var response = await handler.Execute<Request, Response>(new Request(), cancellationToken);
                        return Results.Ok(response);
                    })
                .WithModuleName<LockProfileSelection>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    internal sealed class Handler(
        IModuleDb db,
        IDeviceSessionTokenResolver tokenResolver,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request _, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();

            var token = tokenResolver.ResolveToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                return new Response();
            }

            var tokenHash = DeviceSessionTokens.HashToken(token);
            if (string.IsNullOrWhiteSpace(tokenHash))
            {
                return new Response();
            }

            var session = await db.DeviceSessions.SingleOrDefaultAsync(candidate =>
                    candidate.UserId == userId
                    && candidate.TokenHash == tokenHash
                    && candidate.RevokedOnUtc == null,
                cancellationToken);

            if (session is null)
            {
                return new Response();
            }

            session.ClearSelection(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(cancellationToken);

            return new Response();
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new ApiProblemException(
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized.",
                    code: "unauthorized");
            }

            return userId;
        }
    }
}

