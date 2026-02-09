namespace Kokenz.Shared.App.Profiles;

/// <summary>
/// Shared error codes used by the gateway profile-selection redirect flow (query string -> UI message).
/// Keep codes stable once shipped.
/// </summary>
public static class ProfileSelectionErrors
{
    public const string PinRequired = "pin_required";
    public const string PinInvalid = "pin_invalid";
    public const string PinInvalidFormat = "pin_invalid_format";
    public const string PinLocked = "pin_locked";
    public const string PinNotSet = "pin_not_set";
    public const string ProfileNotFound = "profile_not_found";
    public const string ProfileInactive = "profile_inactive";
    public const string ProfileInvalid = "profile_invalid";
    public const string SelectFailed = "select_failed";

    public static bool IsPinRelated(string? code)
        => code is PinRequired or PinInvalid or PinInvalidFormat or PinLocked or PinNotSet;

    public static string ToUserMessage(string? code) => code switch
    {
        PinRequired => "A PIN is required to select that profile.",
        PinInvalid => "That PIN was incorrect.",
        PinInvalidFormat => "PIN must be 4 or 6 digits.",
        PinLocked => "That profile is locked due to too many PIN attempts. Try again later.",
        PinNotSet => "That profile requires a PIN, but one has not been set yet.",
        ProfileNotFound => "That profile could not be found.",
        ProfileInactive => "That profile is inactive.",
        ProfileInvalid => "Invalid profile selection.",
        _ => "Unable to select that profile."
    };
}

