using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Auth.App.Problems;

/// <summary>
/// Maps Auth module exceptions to HTTP problem descriptors for module API responses.
/// </summary>
/// <remarks>
/// Used by the module API exception middleware to produce RFC7807 <c>ProblemDetails</c> and by the Gateway to translate
/// in-process exceptions into result problems.
/// </remarks>
internal sealed class AuthExceptionProblemMapper : IExceptionProblemMapper
{
    /// <summary>
    /// Attempts to map the supplied exception into a <see cref="ProblemDescriptor"/>.
    /// </summary>
    /// <param name="exception">The exception to map.</param>
    /// <param name="problem">The mapped problem descriptor when successful.</param>
    /// <returns><c>true</c> when a mapping was found; otherwise <c>false</c>.</returns>
    public bool TryMap(Exception exception, out ProblemDescriptor problem)
    {
        switch (exception)
        {
            case ProfileNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Profile not found.",
                    Detail: "Profile is not available.",
                    Code: "profile_not_found",
                    Extensions: BuildExtensions("profile", ex.ProfileId.ToString("D")));
                return true;

            case ProfileInactiveException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Profile is inactive.",
                    Detail: "Profile is inactive.",
                    Code: "profile_inactive",
                    Extensions: BuildExtensions("profile", ex.ProfileId.ToString("D")));
                return true;

            case ParentPinNotSetException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Parent profile PIN is not set.",
                    Detail: "Parent profile PIN is not set.",
                    Code: "pin_not_set",
                    Extensions: BuildExtensions("profile", ex.ProfileId.ToString("D")));
                return true;

            case ParentPinRequiredException:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "PIN is required for parent profiles.",
                    Detail: "PIN is required for parent profiles.",
                    Code: "pin_required");
                return true;

            case CurrentPinRequiredException:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Current PIN is required.",
                    Detail: "Current PIN is required.",
                    Code: "current_pin_required");
                return true;

            case PinLockedException:
                problem = new ProblemDescriptor(
                    StatusCodes.Status423Locked,
                    "PIN verification locked.",
                    Detail: "Too many invalid PIN attempts.",
                    Code: "pin_locked");
                return true;

            case InvalidParentPinException:
                problem = new ProblemDescriptor(
                    StatusCodes.Status403Forbidden,
                    "Invalid PIN.",
                    Detail: "PIN is invalid.",
                    Code: "invalid_pin");
                return true;

            case InvalidCurrentPinException:
                problem = new ProblemDescriptor(
                    StatusCodes.Status403Forbidden,
                    "Invalid PIN.",
                    Detail: "Current PIN is invalid.",
                    Code: "invalid_pin");
                return true;

            case ParentProfileMissingException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Parent profile not found.",
                    Detail: "Parent profile is required.",
                    Code: "parent_profile_missing",
                    Extensions: BuildExtensions("user", ex.UserId.ToString("D")));
                return true;

            case OnlyChildProfilesCanBeEnabledException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Only child profiles can be enabled.",
                    Detail: "Only child profiles can be enabled.",
                    Code: "invalid_profile_type",
                    Extensions: BuildExtensions("profile", ex.ProfileId.ToString("D")));
                return true;

            case OnlyChildProfilesCanBeDisabledException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Only child profiles can be disabled.",
                    Detail: "Only child profiles can be disabled.",
                    Code: "invalid_profile_type",
                    Extensions: BuildExtensions("profile", ex.ProfileId.ToString("D")));
                return true;

            case InvalidResetTokenException:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Invalid reset token.",
                    Detail: "Invalid reset token.",
                    Code: "invalid_reset_token");
                return true;

            case UserNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "User not found.",
                    Detail: "Authenticated user could not be resolved.",
                    Code: "user_not_found",
                    Extensions: BuildExtensions("user", ex.UserId.ToString("D")));
                return true;

            case EmailRequiredException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Email address is required.",
                    Detail: "Email address is required.",
                    Code: "email_required",
                    Extensions: BuildExtensions("user", ex.UserId.ToString("D")));
                return true;

            default:
                problem = default!;
                return false;
        }
    }

    private static IReadOnlyDictionary<string, object?> BuildExtensions(string resource, string identifier)
        => new Dictionary<string, object?>
        {
            ["resource"] = resource,
            ["identifier"] = identifier
        };
}
