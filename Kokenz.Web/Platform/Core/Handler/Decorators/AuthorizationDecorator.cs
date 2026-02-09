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
                    throw new ApiProblemException(
                        StatusCodes.Status403Forbidden,
                        "Forbidden.",
                        code: "forbidden");
                }
            }
        }

        return await next(request, cancellationToken).ConfigureAwait(false);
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

