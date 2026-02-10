using Kokenz.Shared.Results;
using Kokenz.Shared.App.Goals;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Goals;

/// <summary>
/// Gateway (BFF) HTTP endpoint for creating goals with an optional image upload.
/// </summary>
internal sealed class CreateGoalWithImage
{
    /// <summary>
    /// Registers the Gateway endpoint <c>POST /api/gateway/goals</c>.
    /// </summary>
    /// <remarks>
    /// Accepts multipart form data:
    /// - <c>name</c>: the goal name
    /// - <c>image</c> (or <c>file</c>): optional image file
    /// Returns a <see cref="Result{T}"/> envelope so the client contract remains stable across Interactive Auto (server vs WASM).
    /// </remarks>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps the gateway route used by first-party clients to create goals.
        /// </summary>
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
                    var tokenCost = TryParseTokenCost(form["tokenCost"].ToString());
                    var redemptionRequiresApproval = TryParseBool(form["redemptionRequiresApproval"].ToString(), defaultValue: true);
                    var file = form.Files.GetFile("image") ?? form.Files.GetFile("file");

                    Result<GoalCreateResponse> result;
                    if (file is not null)
                    {
                        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType;

                        await using var stream = file.OpenReadStream();
                        var upload = new GoalImageUpload(file.FileName, contentType, stream, file.Length);
                        result = await goalService.Create(name, tokenCost, redemptionRequiresApproval, upload, cancellationToken);
                    }
                    else
                    {
                        result = await goalService.Create(name, tokenCost, redemptionRequiresApproval, null, cancellationToken);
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

        private static int TryParseTokenCost(string? raw)
        {
            return int.TryParse(raw, out var value) && value >= 0 ? value : 0;
        }

        private static bool TryParseBool(string? raw, bool defaultValue)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return defaultValue;
            }

            // HTML form checkboxes often post "on".
            if (string.Equals(raw, "on", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return bool.TryParse(raw, out var value) ? value : defaultValue;
        }
    }
}
