using FluentValidation;
using Kokenz.Shared.Offline.Handlers;
using Kokenz.Shared.Profiles.Api;
using Kokenz.Shared.Profiles.Handlers;
using Kokenz.Shared.Profiles.Sync;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Shared.Profiles;

public static class ProfileServiceCollectionExtensions
{
    public static IServiceCollection AddProfileClientServices(this IServiceCollection services)
    {
        services.AddScoped<ClientHandlerInvoker>();
        services.AddScoped<IProfileService, ClientProfileService>();
        services.AddScoped<IProfileApi, HttpProfileApi>();
        services.AddScoped<IProfileSyncOrchestrator, ProfileSyncOrchestrator>();
        services.AddScoped<IClientHandler<GetProfilesQuery, ProfileListResult>, GetProfilesHandler>();
        services.AddScoped<IClientHandler<CreateParentProfile.Command, CreateProfileResult>, CreateParentProfileHandler>();
        services.AddScoped<IClientHandler<CreateChildProfile.Command, CreateProfileResult>, CreateChildProfileHandler>();
        services.AddScoped<IValidator<CreateParentProfile.Command>, CreateParentProfile.Validator>();
        services.AddScoped<IValidator<CreateChildProfile.Command>, CreateChildProfile.Validator>();
        return services;
    }
}
