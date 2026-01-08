using Kokenz.Web.Platform.Core.Module;

namespace Kokenz.Web.Modules.Planning;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}