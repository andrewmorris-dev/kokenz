using System.Security.Claims;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Platform.Core.Handler.Decorators;

/// <summary>
/// Enforces authorization for in-process handler execution (Interactive Server) so UI calls
/// don't bypass endpoint-level <c>.RequireAuthorization(...)</c>.
/// </summary>
public sealed class AuthorizationDecorator(
    IAuthorizationService authorizationService,
    IHttpContextAccessor? httpContextAccessor = null,
    AuthenticationStateProvider? auth = null) : IHandlerDecorator
{
    public async Task<TResponse> Invoke<TRequest, TResponse>(
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        TRequest request,
        CancellationToken cancellationToken)
    {
        if (request is IAuthorizeRequest authorizeRequest)
        {
            var user = await ResolveUserAsync();
            if (user?.Identity?.IsAuthenticated != true)
            {
                throw new ApiProblemException(
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized.",
                    code: "unauthorized");
            }

            foreach (var policy in authorizeRequest.Policies)
            {
                if (string.IsNullOrWhiteSpace(policy))
                {
                    continue;
                }

                var result = await authorizationService.AuthorizeAsync(user, resource: null, policy);
                if (!result.Succeeded)
                {
                    throw CreateForbiddenProblem(policy);
                }
            }
        }

        return await next(request, cancellationToken).ConfigureAwait(false);
    }

    private static ApiProblemException CreateForbiddenProblem(string policy)
    {
        if (string.Equals(policy, IdentityPolicyNames.ParentProfile, StringComparison.Ordinal))
        {
            return new ApiProblemException(
                StatusCodes.Status403Forbidden,
                "Parent profile required.",
                detail: "Select a parent profile and enter your PIN to continue.",
                code: "parent_profile_required");
        }

        if (string.Equals(policy, IdentityPolicyNames.ChildProfile, StringComparison.Ordinal))
        {
            return new ApiProblemException(
                StatusCodes.Status403Forbidden,
                "Child profile required.",
                detail: "Select a child profile to continue.",
                code: "child_profile_required");
        }

        if (string.Equals(policy, IdentityPolicyNames.Profile, StringComparison.Ordinal))
        {
            return new ApiProblemException(
                StatusCodes.Status403Forbidden,
                "Profile required.",
                detail: "Select a profile to continue.",
                code: "profile_required");
        }

        if (string.Equals(policy, IdentityPolicyNames.ActiveAccount, StringComparison.Ordinal))
        {
            return new ApiProblemException(
                StatusCodes.Status403Forbidden,
                "Active account required.",
                detail: "This action requires an active account.",
                code: "active_account_required");
        }

        return new ApiProblemException(
            StatusCodes.Status403Forbidden,
            "Forbidden.",
            code: "forbidden");
    }

    private async Task<ClaimsPrincipal?> ResolveUserAsync()
    {
        var httpUser = httpContextAccessor?.HttpContext?.User;
        if (httpUser?.Identity?.IsAuthenticated == true)
        {
            return httpUser;
        }

        if (auth is not null)
        {
            var state = await auth.GetAuthenticationStateAsync();
            return state.User;
        }

        return httpUser;
    }
}
