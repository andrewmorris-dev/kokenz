using Kokenz.Web.Modules.Media.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Media.App.Assets;

internal class DownloadAsset
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/media/assets/{id:guid}", async (IMediaStorage storage, Guid id, CancellationToken cancellationToken) =>
                {
                    var download = await storage.DownloadAsync(id, cancellationToken);
                    return download is null
                        ? Results.NotFound()
                        : Results.File(download.Content, download.Asset.ContentType, download.Asset.FileName);
                })
                .WithModuleName<DownloadAsset>()
                .WithTags("Media");
        }
    }
}
