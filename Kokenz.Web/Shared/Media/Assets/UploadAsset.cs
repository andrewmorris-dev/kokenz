using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Shared.Media.Assets;

public class UploadAsset
{
    public record Request(IFormFile File);

    public record Response(Guid Id, string FileName, string ContentType, long SizeBytes, string DownloadUrl);
}
