namespace Kokenz.Web.Modules.Auth.App.Problems;

/// <summary>
/// Exception thrown when a requested profile cannot be found or accessed.
/// </summary>
public sealed class ProfileNotFoundException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

/// <summary>
/// Exception thrown when a profile exists but is inactive (inactivated or deleted).
/// </summary>
public sealed class ProfileInactiveException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

/// <summary>
/// Exception thrown when a parent profile requires a PIN but no PIN has been set.
/// </summary>
public sealed class ParentPinNotSetException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

/// <summary>
/// Exception thrown when a parent profile selection requires a PIN but no PIN was supplied.
/// </summary>
public sealed class ParentPinRequiredException : Exception
{
}

/// <summary>
/// Exception thrown when changing a PIN requires the current PIN but it was not supplied.
/// </summary>
public sealed class CurrentPinRequiredException : Exception
{
}

/// <summary>
/// Exception thrown when PIN verification is locked due to repeated failed attempts.
/// </summary>
public sealed class PinLockedException : Exception
{
}

/// <summary>
/// Exception thrown when a supplied parent PIN is invalid.
/// </summary>
public sealed class InvalidParentPinException : Exception
{
}

/// <summary>
/// Exception thrown when a supplied current PIN is invalid.
/// </summary>
public sealed class InvalidCurrentPinException : Exception
{
}

/// <summary>
/// Exception thrown when the authenticated user does not have an active parent profile in the current context.
/// </summary>
public sealed class ParentProfileMissingException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

/// <summary>
/// Exception thrown when attempting to enable a profile that is not a child profile.
/// </summary>
public sealed class OnlyChildProfilesCanBeEnabledException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

/// <summary>
/// Exception thrown when attempting to disable a profile that is not a child profile.
/// </summary>
public sealed class OnlyChildProfilesCanBeDisabledException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

/// <summary>
/// Exception thrown when a parent PIN reset token is invalid or cannot be verified.
/// </summary>
public sealed class InvalidResetTokenException : Exception
{
}

/// <summary>
/// Exception thrown when an authenticated user id cannot be resolved to an application user.
/// </summary>
public sealed class UserNotFoundException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

/// <summary>
/// Exception thrown when an operation requires an email address for the user but none is available.
/// </summary>
public sealed class EmailRequiredException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}
