using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using SharedGetProfiles = Kokenz.Web.Shared.Auth.Profiles.GetProfiles;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class GetProfiles
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/profiles", async (
                    IProfileService profileService,
                    CancellationToken cancellationToken) =>
                {
                    var result = await profileService.GetProfilesAsync(false, cancellationToken);
                    if (!result.IsSuccess || result.Value is null)
                    {
                        var failure = Result<SharedGetProfiles.Response>.Failure(result.Problem!);
                        var statusCode = failure.StatusCode ?? StatusCodes.Status500InternalServerError;
                        return Results.Json(failure, statusCode: statusCode);
                    }

                    var profiles = result.Value.Profiles
                        .Select(profile => new SharedGetProfiles.ProfileSummary(
                            profile.Id,
                            profile.Name,
                            profile.Type.ToApiString(),
                            profile.IsActive,
                            profile.RequiresPin,
                            profile.IsPinLocked))
                        .ToList();

                    var response = new SharedGetProfiles.Response(profiles, result.Value.ActiveProfileId);
                    return Results.Ok(Result<SharedGetProfiles.Response>.Success(response));
                })
                .WithModuleName<GetProfiles>()
                .WithTags("Gateway")
                .RequireAuthorization();
        }
    }
}
