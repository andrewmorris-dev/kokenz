using Microsoft.Extensions.Hosting;

namespace Kokenz.Web.Platform.Core.Module;

public static class HostEnvironmentExtensions
{
    public static bool IsLocalLikeEnvironment(this IHostEnvironment environment) =>
        environment.IsDevelopment()
        || environment.IsEnvironment("Testing")
        || environment.IsEnvironment("Preview");
}
