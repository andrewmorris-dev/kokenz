using Kokenz.Web.Modules.Auth.Domain.Model;
using Microsoft.AspNetCore.Authorization;

namespace Kokenz.Web.Modules.Auth.Policies;

/// <summary>
/// Authorization requirement that ensures a request is associated with a selected active profile.
/// </summary>
/// <remarks>
/// When <see cref="RequiredType"/> is provided, the selected profile must also match the required profile type
/// (for example parent).
/// </remarks>
public sealed class ProfileRequirement(ProfileType? requiredType) : IAuthorizationRequirement
{
    /// <summary>
    /// Optional required profile type.
    /// </summary>
    public ProfileType? RequiredType { get; } = requiredType;
}
