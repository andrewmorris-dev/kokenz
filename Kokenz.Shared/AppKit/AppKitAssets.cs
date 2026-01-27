namespace Kokenz.Shared.AppKit;

public static class AppKitAssets
{
    public const string BasePath = "_content/Kokenz.Shared/appkit/ltr";
    public const string RtlBasePath = "_content/Kokenz.Shared/appkit/rtl";

    public static string Path(string relative) => $"{BasePath}/{relative}";
    public static string PathRtl(string relative) => $"{RtlBasePath}/{relative}";
}
