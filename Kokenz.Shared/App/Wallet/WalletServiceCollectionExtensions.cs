using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Shared.App.Wallet;

public static class WalletServiceCollectionExtensions
{
    public static IServiceCollection AddWalletClientServices(this IServiceCollection services)
    {
        services.AddScoped<IWalletService, HttpWalletService>();
        return services;
    }
}

