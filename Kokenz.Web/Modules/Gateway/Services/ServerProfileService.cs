using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Shared.Auth.Profiles;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class ServerProfileService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers) : IProfileService
{
    public event Action? ProfilesChanged;

    public async Task<Result<ProfileListResult>> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await handler.Execute<GetProfiles.Request, GetProfiles.Response>(new GetProfiles.Request(), cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var profiles = response.Profiles
                .Select(profile => new ProfileSummary(
                    profile.Id,
                    profile.Name,
                    ProfileTypeExtensions.FromApi(profile.Type),
                    profile.IsActive,
                    profile.RequiresPin,
                    profile.IsPinLocked,
                    SyncStatus.Synced,
                    now))
                .ToList();

            return Result<ProfileListResult>.Success(new ProfileListResult(profiles, response.ActiveProfileId, false));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return GatewayResultMapper.FromException<ProfileListResult>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load profiles.");
        }
    }

    public async Task<Result<CreateProfileResult>> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            CreateProfileResult create;
            if (request.Type == ProfileType.Parent)
            {
                var response = await handler.Execute<CreateParentProfile.Request, CreateParentProfile.Response>(
                    new CreateParentProfile.Request(request.Name),
                    cancellationToken);
                create = new CreateProfileResult(response.ProfileId, response.Created, false, null);
            }
            else
            {
                var child = await handler.Execute<CreateChildProfile.Request, CreateChildProfile.Response>(
                    new CreateChildProfile.Request(request.Name),
                    cancellationToken);
                create = new CreateProfileResult(child.ProfileId, true, false, null);
            }

            if (create.ProfileId != Guid.Empty)
            {
                ProfilesChanged?.Invoke();
            }

            return Result<CreateProfileResult>.Success(create);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<CreateProfileResult>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to create profile.");
        }
    }
}
