using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for clearing any profile-specific sign-in state for the current user.
/// </summary>
internal class ClearProfile : Kokenz.Web.Shared.Auth.Profiles.ClearProfile
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for clearing profile selection.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/clear</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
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
    
    /// <summary>
    /// Reissues the application sign-in without additional claims to clear profile selection state.
    /// </summary>
    internal sealed class Handler(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IHttpContextAccessor httpContextAccessor,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Response>
    {
        /// <summary>
        /// Clears profile state by re-signing in the current user.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>An empty response.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the authenticated user or HTTP context cannot be resolved.</exception>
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
