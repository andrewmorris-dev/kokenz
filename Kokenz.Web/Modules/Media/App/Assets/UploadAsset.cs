using FluentValidation;
using Kokenz.Web.Modules.Media.Options;
using Kokenz.Web.Modules.Media.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Media.App.Assets;

internal class UploadAsset : Kokenz.Web.Shared.Media.Assets.UploadAsset
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/media/assets", async (HandlerInvoker handler, IFormFile file, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(file), cancellationToken);
                    return Results.Created(response.DownloadUrl, response);
                })
                .WithModuleName<UploadAsset>()
                .WithTags("Media")
                .DisableAntiforgery();
        }
    }

    internal sealed class Handler(IMediaStorage storage) : IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var asset = await storage.UploadAsync(request.File, cancellationToken);
            var downloadUrl = $"/api/media/assets/{asset.Id:D}";
            return new Response(asset.Id, asset.FileName, asset.ContentType, asset.SizeBytes, downloadUrl);
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator(IOptions<MediaOptions> options)
        {
            var maxBytes = options.Value.MaxUploadBytes;
            var allowedTypes = new HashSet<string>(
                options.Value.AllowedContentTypes ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            RuleFor(request => request.File)
                .NotNull()
                .WithMessage("File is required.");

            When(request => request.File is not null, () =>
            {
                RuleFor(request => request.File.Length)
                    .GreaterThan(0)
                    .WithMessage("File is empty.")
                    .LessThanOrEqualTo(maxBytes)
                    .WithMessage($"File exceeds the {maxBytes} byte upload limit.");

                RuleFor(request => request.File.ContentType)
                    .NotEmpty()
                    .WithMessage("File content type is required.")
                    .Must(contentType => allowedTypes.Count == 0 || allowedTypes.Contains(contentType))
                    .WithMessage("File content type is not allowed.");
            });
        }
    }
}
