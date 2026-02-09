using FluentValidation;
using Kokenz.Shared.App.Profiles.Gateway;
using Kokenz.Shared.App.Profiles.Handlers;
using Kokenz.Shared.App.Profiles.Sync;
using Kokenz.Shared.Offline.Handlers;
using Kokenz.Shared.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kokenz.Shared.App.Profiles;

public static class ProfileServiceCollectionExtensions
{
    public static IServiceCollection AddProfileClientServices(this IServiceCollection services)
    {
        services.TryAddSingleton<IDeviceSessionTokenStore, NullDeviceSessionTokenStore>();
        services.AddScoped<ClientHandlerInvoker>();

        // UI-facing services
        services.AddScoped<IProfileService, ClientProfileService>();
        services.AddScoped<IProfileSessionService, HttpProfileSessionService>();

        // Internal transport seam used by the handler pipeline (not intended for direct UI use).
        services.AddScoped<IProfilesGatewayClient, HttpProfilesGatewayClient>();

        // Offline-first pipeline (handlers + sync)
        services.AddScoped<IProfileSyncOrchestrator, ProfileSyncOrchestrator>();
        services.AddScoped<IClientHandler<GetProfilesQuery, ProfileListResult>, GetProfilesHandler>();
        services.AddScoped<IClientHandler<CreateParentProfile.Command, CreateProfileResult>, CreateParentProfileHandler>();
        services.AddScoped<IClientHandler<CreateChildProfile.Command, CreateProfileResult>, CreateChildProfileHandler>();
        services.AddScoped<IValidator<CreateParentProfile.Command>, CreateParentProfile.Validator>();
        services.AddScoped<IValidator<CreateChildProfile.Command>, CreateChildProfile.Validator>();
        return services;
    }
}
