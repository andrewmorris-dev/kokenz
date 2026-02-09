namespace Kokenz.Shared.App.Profiles;

public static class ProfileTypeExtensions
{
    public static ProfileType FromApi(string value)
    {
        if (string.Equals(value, "parent", StringComparison.OrdinalIgnoreCase))
        {
            return ProfileType.Parent;
        }

        if (string.Equals(value, "child", StringComparison.OrdinalIgnoreCase))
        {
            return ProfileType.Child;
        }

        throw new ArgumentOutOfRangeException(nameof(value), $"Unknown profile type '{value}'.");
    }

    public static string ToApiString(this ProfileType type) => type switch
    {
        ProfileType.Parent => "parent",
        ProfileType.Child => "child",
        _ => "child"
    };
}

