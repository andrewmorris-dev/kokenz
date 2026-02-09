using System;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Offline.Handlers;
using Kokenz.Shared.Profiles.Handlers;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.Profiles;

internal sealed class ClientProfileService : IProfileService, IDisposable
{
    private readonly ClientHandlerInvoker _invoker;
    private readonly IProfileStore _store;

    public ClientProfileService(ClientHandlerInvoker invoker, IProfileStore store)
    {
        _invoker = invoker;
        _store = store;
        _store.ProfilesChanged += HandleProfilesChanged;
    }

    public event Action? ProfilesChanged;

    public async Task<Result<ProfileListResult>> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _invoker.Execute<GetProfilesQuery, ProfileListResult>(
                new GetProfilesQuery(forceRefresh),
                cancellationToken);

            return Result<ProfileListResult>.Success(result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Result<ProfileListResult>.Failure(new ResultProblem(
                "Failed to load profiles.",
                ex.Message,
                500,
                Code: ProfileProblemCodes.ProfilesLoadFailed));
        }
    }

    public async Task<Result<CreateProfileResult>> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = request.Type == ProfileType.Parent
                ? await _invoker.Execute<CreateParentProfile.Command, CreateProfileResult>(
                    new CreateParentProfile.Command(request.Name),
                    cancellationToken)
                : await _invoker.Execute<CreateChildProfile.Command, CreateProfileResult>(
                    new CreateChildProfile.Command(request.Name),
                    cancellationToken);

            if (result.Success)
            {
                return Result<CreateProfileResult>.Success(result);
            }

            return Result<CreateProfileResult>.Failure(new ResultProblem(
                "Failed to create profile.",
                result.Error ?? "P" +
                "" +
                "rofile creation failed.",
                400,
                Code: ProfileProblemCodes.ProfileCreateFailed));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Result<CreateProfileResult>.Failure(new ResultProblem(
                "Failed to create profile.",
                ex.Message,
                500,
                Code: ProfileProblemCodes.ProfileCreateFailed));
        }
    }

    public void Dispose()
    {
        _store.ProfilesChanged -= HandleProfilesChanged;
    }

    private void HandleProfilesChanged()
    {
        ProfilesChanged?.Invoke();
    }
}
