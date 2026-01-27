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
                        return Results.BadRequest(new { error = "Multipart form data is required." });
                    }

                    var form = await request.ReadFormAsync(cancellationToken);
                    var name = form["name"].ToString();
                    var file = form.Files.GetFile("image") ?? form.Files.GetFile("file");

                    GoalCreateResult response;
                    if (file is not null)
                    {
                        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType;

                        await using var stream = file.OpenReadStream();
                        var upload = new GoalImageUpload(file.FileName, contentType, stream, file.Length);
                        response = await goalService.Create(name, upload, cancellationToken);
                    }
                    else
                    {
                        response = await goalService.Create(name, null, cancellationToken);
                    }

                    return Results.Created($"/api/planning/goals/{response.GoalId:D}", response);
                })
                .WithModuleName<CreateGoalWithImage>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}


