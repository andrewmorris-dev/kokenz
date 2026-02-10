namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared response contract for clearing the active profile selection for the current user.
/// </summary>
public class ClearProfile
{
    /// <summary>
    /// Indicates the clear operation completed.
    /// </summary>
    public record Response
    {
        public static readonly Response Instance = new();
    }
}
