namespace Kokenz.Web.Modules.Auth.App.Problems;

internal sealed class ProfileNotFoundException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

internal sealed class ProfileInactiveException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

internal sealed class ParentPinNotSetException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

internal sealed class ParentPinRequiredException : Exception
{
}

internal sealed class CurrentPinRequiredException : Exception
{
}

internal sealed class PinLockedException : Exception
{
}

internal sealed class InvalidParentPinException : Exception
{
}

internal sealed class InvalidCurrentPinException : Exception
{
}

internal sealed class ParentProfileMissingException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

internal sealed class OnlyChildProfilesCanBeEnabledException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

internal sealed class OnlyChildProfilesCanBeDisabledException(Guid profileId) : Exception
{
    public Guid ProfileId { get; } = profileId;
}

internal sealed class InvalidResetTokenException : Exception
{
}

internal sealed class UserNotFoundException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

internal sealed class EmailRequiredException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

