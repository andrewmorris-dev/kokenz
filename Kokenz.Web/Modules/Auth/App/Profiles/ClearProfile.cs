using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class ClearProfile : Kokenz.Web.Shared.Auth.Profiles.ClearProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/clear", async (HandlerInvoker handler, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Response>(cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<ClearProfile>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }
    
    internal sealed class Handler(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IHttpContextAccessor httpContextAccessor,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Response>
    {
        public async Task<Response> Execute(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }
            
            var currentUser = await userManager.FindByIdAsync(userId.ToString());
            if (currentUser is null)
            {
                throw new InvalidOperationException("Authenticated user could not be resolved.");
            }
            
            var httpContext = httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException("HTTP context is not available for profile sign-in.");

            var authResult = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            var isPersistent = authResult.Properties?.IsPersistent ?? false;

            await signInManager.SignInWithClaimsAsync(currentUser, isPersistent, Array.Empty<Claim>());
            return new Response();
        }
    }
}
