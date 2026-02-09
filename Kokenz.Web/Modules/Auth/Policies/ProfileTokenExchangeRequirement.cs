using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Auth.Policies;

/// <summary>
/// Authorization requirement for exchanging a selected profile into an API token.
/// </summary>
public sealed class ProfileTokenExchangeRequirement : IAuthorizationRequirement;

/// <summary>
/// Evaluates <see cref="ProfileTokenExchangeRequirement"/> by allowing either cookie-authenticated users or
/// requests from the configured first-party application client.
/// </summary>
public sealed class ProfileTokenExchangeAuthorizationHandler(IOptions<AuthOptions> options)
    : AuthorizationHandler<ProfileTokenExchangeRequirement>
{
    /// <summary>
    /// Succeeds when the user is cookie authenticated, or when the access token contains the expected scope and client id.
    /// </summary>
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ProfileTokenExchangeRequirement requirement)
    {
        if (HasCookieIdentity(context.User))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (HasScope(context.User, options.Value.ApiScope)
            && HasClientId(context.User, options.Value.AppClient.ClientId))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    private static bool HasCookieIdentity(ClaimsPrincipal user)
    {
        return user.Identities.Any(identity =>
            identity.IsAuthenticated &&
            string.Equals(identity.AuthenticationType, IdentityConstants.ApplicationScheme, StringComparison.Ordinal));
    }

    private static bool HasScope(ClaimsPrincipal user, string scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            return false;
        }

        foreach (var claim in user.FindAll("scope"))
        {
            var values = claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (values.Any(value => string.Equals(value, scope, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasClientId(ClaimsPrincipal user, string clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return false;
        }

        var claim = user.FindFirst("client_id") ?? user.FindFirst("clientId");
        return claim is not null
            && string.Equals(claim.Value, clientId, StringComparison.OrdinalIgnoreCase);
    }
}
