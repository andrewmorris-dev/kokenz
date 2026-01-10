using Kokenz.Web.Modules.Media.Domain.Model;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Media.Services;

public interface IMediaStorage
{
    Task<MediaAsset> UploadAsync(IFormFile file, CancellationToken cancellationToken);

    Task<MediaAssetDownload?> DownloadAsync(Guid id, CancellationToken cancellationToken);
}

public sealed record MediaAssetDownload(MediaAsset Asset, Stream Content);
