namespace Kokenz.Web.Platform.Core.Identity;

/// <summary>
/// Stores the current device-session token for non-HTTP execution contexts (ex: Blazor Server circuits).
/// </summary>
public interface IDeviceSessionTokenAccessor
{
    string? Token { get; set; }
}

public sealed class DeviceSessionTokenAccessor : IDeviceSessionTokenAccessor
{
    public string? Token { get; set; }
}

