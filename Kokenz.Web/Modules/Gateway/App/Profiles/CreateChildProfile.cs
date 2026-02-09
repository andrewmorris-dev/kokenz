using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using SharedCreateChildProfile = Kokenz.Web.Shared.Auth.Profiles.CreateChildProfile;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class CreateChildProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/children", async (
                    IProfileService profileService,
                    SharedCreateChildProfile.Request request,
                    CancellationToken cancellationToken) =>
                {
                    var createResult = await profileService.CreateProfileAsync(
                        new CreateProfileRequest(request.Name, ProfileType.Child),
                        cancellationToken);

                    if (!createResult.IsSuccess || createResult.Value is null)
                    {
                        var failure = Result<SharedCreateChildProfile.Response>.Failure(createResult.Problem!);
                        var statusCode = failure.StatusCode ?? StatusCodes.Status500InternalServerError;
                        return Results.Json(failure, statusCode: statusCode);
                    }

                    var response = new SharedCreateChildProfile.Response(createResult.Value.ProfileId);
                    var result = Result<SharedCreateChildProfile.Response>.Success(response);
                    return Results.Created($"/api/gateway/profiles/{response.ProfileId:N}", result);
                })
                .WithModuleName<CreateChildProfile>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }
}
