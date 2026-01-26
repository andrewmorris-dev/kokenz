using Kokenz.Web.Modules.Auth.Domain.Model;
using Microsoft.AspNetCore.Authorization;

namespace Kokenz.Web.Modules.Auth.Policies;

public sealed class ProfileRequirement(ProfileType? requiredType) : IAuthorizationRequirement
{
    public ProfileType? RequiredType { get; } = requiredType;
}
