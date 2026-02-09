namespace Kokenz.Web.Platform.Core.Identity;

/// <summary>
/// Marks a handler request as requiring authorization policies when executed in-process (ex: Blazor Server).
/// </summary>
public interface IAuthorizeRequest
{
    IReadOnlyCollection<string> Policies { get; }
}

