namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Indicates whether a profile is a parent or child profile within a household.
/// </summary>
public enum ProfileType
{
    /// <summary>
    /// Parent profile with elevated permissions (for example PIN operations).
    /// </summary>
    Parent = 0,
    /// <summary>
    /// Child profile with restricted access.
    /// </summary>
    Child = 1
}
