using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Shared.App.Chores;

public static class ChoreServiceCollectionExtensions
{
    public static IServiceCollection AddChoreClientServices(this IServiceCollection services)
    {
        services.AddScoped<IChoreService, HttpChoreService>();
        return services;
    }
}

