using Kokenz.Web.Modules.Auth.Domain.Model;
using Microsoft.AspNetCore.Authorization;

namespace Kokenz.Web.Modules.Auth.Policies;

public sealed class ProfileAuthorizationHandler : AuthorizationHandler<ProfileRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ProfileRequirement requirement)
    {
        var profileId = context.User.FindFirst(AuthClaimTypes.ProfileId)?.Value;
        var profileType = context.User.FindFirst(AuthClaimTypes.ProfileType)?.Value;

        if (string.IsNullOrWhiteSpace(profileId) || string.IsNullOrWhiteSpace(profileType))
        {
            return Task.CompletedTask;
        }

        if (requirement.RequiredType is ProfileType required)
        {
            var requiredValue = required.ToString().ToLowerInvariant();
            if (!string.Equals(profileType, requiredValue, StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }
        }

        context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
