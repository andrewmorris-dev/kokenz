using Kokenz.Web.Platform.Core.Data.Seeder;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.Extensions.Hosting;

namespace Kokenz.Web.Modules.Planning;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        builder.Services.AddSeeder<Data.Seeder>(RunMode.SingleRun);

        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
