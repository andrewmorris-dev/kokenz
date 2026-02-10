using FluentValidation;
using Kokenz.Shared.Results;
using Kokenz.Shared.App.Goals;
using PlanningAttachGoalImage = Kokenz.Web.Modules.Planning.App.Goals.AttachGoalImage;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Media.Assets;
using PlanningGetGoals = Kokenz.Web.Shared.Planning.Goals.GetGoals;
using Kokenz.Web.Shared.Planning.Goals;

namespace Kokenz.Web.Modules.Gateway.Services;

/// <summary>
/// Gateway (BFF) implementation of <see cref="IGoalService"/> for listing and creating goals.
/// </summary>
/// <remarks>
/// Orchestrates cross-module work:
/// - Lists goals by querying the Planning module and mapping results into UI models.
/// - Creates goals in the Planning module and optionally uploads the image via the Media module and attaches it back to the goal.
/// Goal creation is treated as the primary operation; image upload/attach failures are surfaced in the response while still
/// returning a successful goal create result.
/// </remarks>
public class GoalService(HandlerInvoker handler, IEnumerable<IExceptionProblemMapper> problemMappers) : IGoalService
{
    /// <summary>
    /// Loads the goals for the active household context.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A <see cref="Result{T}"/> containing a goals page model.</returns>
    public async Task<Result<GoalsPageModel>> Get(CancellationToken cancellationToken = default)
    {
        PlanningGetGoals.Response response;

        try
        {
            response = await handler.Execute<PlanningGetGoals.Request, PlanningGetGoals.Response>(
                new PlanningGetGoals.Request(),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<GoalsPageModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load goals.");
        }

        var items = response.Goals
            .Select(goal => new GoalSummaryModel(
                goal.Id,
                goal.Name,
                goal.ImageAssetId,
                goal.ImageAssetId is { } assetId ? $"/api/media/assets/{assetId:D}" : null,
                goal.TokenCost,
                goal.RedemptionRequiresApproval))
            .ToList();

        return Result<GoalsPageModel>.Success(new GoalsPageModel(items));
    }

    /// <summary>
    /// Creates a goal and optionally uploads/attaches an image.
    /// </summary>
    /// <param name="name">The goal name.</param>
    /// <param name="image">Optional image upload payload.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> containing the create response. Failures are returned when goal creation fails; image failures are
    /// reported via the response <c>ImageStatus</c> and <c>ImageError</c> fields.
    /// </returns>
    public async Task<Result<GoalCreateResponse>> Create(
        string name,
        int tokenCost,
        bool redemptionRequiresApproval,
        GoalImageUpload? image,
        CancellationToken cancellationToken = default)
    {
        CreateGoal.Response goalResponse;

        try
        {
            goalResponse = await handler.Execute<CreateGoal.Request, CreateGoal.Response>(
                new CreateGoal.Request(name, tokenCost, redemptionRequiresApproval),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<GoalCreateResponse>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to create goal.");
        }

        if (image is null)
        {
            return Result<GoalCreateResponse>.Success(new GoalCreateResponse(
                goalResponse.Id,
                MediaAssetId: null,
                MediaDownloadUrl: null,
                ImageStatus: GoalImageStatus.None,
                ImageError: null));
        }

        Guid? mediaAssetId = null;
        string? mediaDownloadUrl = null;
        GoalImageStatus imageStatus;
        string? imageError = null;

        try
        {
            var formFile = CreateFormFile(image);
            var uploadResponse = await handler.Execute<UploadAsset.Request, UploadAsset.Response>(
                new UploadAsset.Request(formFile),
                cancellationToken);

            mediaAssetId = uploadResponse.Id;
            mediaDownloadUrl = uploadResponse.DownloadUrl;
            imageStatus = GoalImageStatus.Uploaded;

            try
            {
                await handler.Execute<PlanningAttachGoalImage.Command, AttachGoalImage.Response>(
                    new PlanningAttachGoalImage.Command(goalResponse.Id, uploadResponse.Id), cancellationToken);
                imageStatus = GoalImageStatus.Attached;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                imageError = BuildImageError("Image uploaded but could not be attached.", ex);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            imageStatus = GoalImageStatus.Failed;
            imageError = BuildImageError("Image upload failed.", ex);
        }

        return Result<GoalCreateResponse>.Success(new GoalCreateResponse(
            goalResponse.Id,
            mediaAssetId,
            mediaDownloadUrl,
            imageStatus,
            imageError));
    }

    private static IFormFile CreateFormFile(GoalImageUpload image)
    {
        // Why: downstream upload handlers may assume the stream starts at position 0.
        if (image.Content.CanSeek)
        {
            image.Content.Position = 0;
        }

        var contentType = string.IsNullOrWhiteSpace(image.ContentType)
            ? "application/octet-stream"
            : image.ContentType;

        var file = new FormFile(image.Content, 0, image.Length, "file", image.FileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };

        return file;
    }

    private static string BuildImageError(string prefix, Exception exception)
    {
        var detail = DescribeException(exception);
        return string.IsNullOrWhiteSpace(detail)
            ? prefix
            : $"{prefix} {detail}";
    }

    private static string DescribeException(Exception exception)
    {
        if (exception is ValidationException validation)
        {
            var errors = validation.Errors
                .Select(error => error?.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (errors.Length > 0)
            {
                return string.Join("; ", errors);
            }
        }

        return exception.Message;
    }
}
