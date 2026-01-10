using FluentValidation;
using Kokenz.Web.Client.Services;
using PlanningAttachGoalImage = Kokenz.Web.Modules.Planning.App.Goals.AttachGoalImage;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Media.Assets;
using Kokenz.Web.Shared.Planning.Goals;

namespace Kokenz.Web.Modules.Gateway.Services;

public class GoalService(HandlerInvoker handler) : IGoalService
{
    public async Task<GoalCreateResult> Create(string name, GoalImageUpload? image, CancellationToken cancellationToken = default)
    {
        var goalResponse = await handler.Execute<CreateGoal.Request, CreateGoal.Response>(
            new CreateGoal.Request(name), cancellationToken);

        if (image is null)
        {
            return new GoalCreateResult(goalResponse.Id, null, null, GoalImageStatus.None, null);
        }

        Guid? mediaAssetId = null;
        string? mediaDownloadUrl = null;
        var imageStatus = GoalImageStatus.None;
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

        return new GoalCreateResult(goalResponse.Id, mediaAssetId, mediaDownloadUrl, imageStatus, imageError);
    }

    private static IFormFile CreateFormFile(GoalImageUpload image)
    {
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
