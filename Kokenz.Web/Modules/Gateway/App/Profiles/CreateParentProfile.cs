using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using SharedCreateParentProfile = Kokenz.Web.Shared.Auth.Profiles.CreateParentProfile;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class CreateParentProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/parent", async (
                    IProfileService profileService,
                    SharedCreateParentProfile.Request request,
                    CancellationToken cancellationToken) =>
                {
                    var createResult = await profileService.CreateProfileAsync(
                        new CreateProfileRequest(request.Name, ProfileType.Parent),
                        cancellationToken);

                    if (!createResult.IsSuccess || createResult.Value is null)
                    {
                        var failure = Result<SharedCreateParentProfile.Response>.Failure(createResult.Problem!);
                        var statusCode = failure.StatusCode ?? StatusCodes.Status500InternalServerError;
                        return Results.Json(failure, statusCode: statusCode);
                    }

                    var response = new SharedCreateParentProfile.Response(createResult.Value.ProfileId, createResult.Value.Created);
                    var result = Result<SharedCreateParentProfile.Response>.Success(response);

                    return response.Created
                        ? Results.Created($"/api/gateway/profiles/{response.ProfileId:N}", result)
                        : Results.Ok(result);
                })
                .WithModuleName<CreateParentProfile>()
                .WithTags("Gateway")
                .RequireAuthorization();
        }
    }
}
