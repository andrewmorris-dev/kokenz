using Kokenz.Shared.Results;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Goals;

internal sealed class CreateGoalWithImage
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/goals", async (HttpRequest request, IGoalService goalService, CancellationToken cancellationToken) =>
                {
                    if (!request.HasFormContentType)
                    {
                        var problem = new ResultProblem(
                            "Invalid request.",
                            "Multipart form data is required.",
                            StatusCodes.Status400BadRequest,
                            Code: "invalid_request");

                        return Results.Json(Result<GoalCreateResponse>.Failure(problem), statusCode: problem.StatusCode);
                    }

                    var form = await request.ReadFormAsync(cancellationToken);
                    var name = form["name"].ToString();
                    var file = form.Files.GetFile("image") ?? form.Files.GetFile("file");

                    Result<GoalCreateResponse> result;
                    if (file is not null)
                    {
                        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType;

                        await using var stream = file.OpenReadStream();
                        var upload = new GoalImageUpload(file.FileName, contentType, stream, file.Length);
                        result = await goalService.Create(name, upload, cancellationToken);
                    }
                    else
                    {
                        result = await goalService.Create(name, null, cancellationToken);
                    }

                    if (result.IsSuccess && result.Value is not null)
                    {
                        return Results.Created($"/api/planning/goals/{result.Value.GoalId:D}", result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<CreateGoalWithImage>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}
