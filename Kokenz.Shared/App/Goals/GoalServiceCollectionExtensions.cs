using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Shared.App.Goals;

public static class GoalServiceCollectionExtensions
{
    public static IServiceCollection AddGoalClientServices(this IServiceCollection services)
    {
        services.AddScoped<IGoalService, HttpGoalService>();
        return services;
    }
}

