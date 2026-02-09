namespace Kokenz.Web.Platform.Core.Identity;

public static class DeviceSessionToken
{
    public static class Cookie
    {
        public const string Name = "Kokenz.DeviceSession";
    }

    public static class Header
    {
        public const string Name = "X-Kokenz-Device-Session";
    }
}

