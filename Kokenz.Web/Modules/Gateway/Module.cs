using Kokenz.Web.Client.Services;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Gateway.Services;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kokenz.Web.Modules.Gateway;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("kokenz");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'kokenz' is not configured. Ensure the AppHost references the database resource or set ConnectionStrings:kokenz.");
        }

        builder.Services.AddSingleton<NpgsqlDataSource>(_ =>
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            return dataSourceBuilder.Build();
        });

        builder.Services.AddDbContext<AppDb>((serviceProvider, options) =>
        {
            var dataSource = serviceProvider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
        builder.Services.AddModuleDbInterfaces(typeof(AppDb));

        builder.Services.AddDbContext<AppDbReadOnly>((serviceProvider, options) =>
        {
            var dataSource = serviceProvider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
        builder.Services.AddModuleDbInterfaces(typeof(AppDbReadOnly));

        builder.Services.AddScoped<IGoalService, GoalService>();

        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
