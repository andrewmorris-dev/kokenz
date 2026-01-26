using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Kokenz.Web.Modules.Messaging.Options;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Messaging.Storage;

public sealed class AzureBlobMessageBodyStorage : IMessageBodyStorage
{
    private readonly BlobContainerClient _container;
    private readonly string _rootPrefix;

    public AzureBlobMessageBodyStorage(BlobContainerClient container, IOptions<MessagingOptions> options)
    {
        _container = container ?? throw new ArgumentNullException(nameof(container));

        var storageOptions = options?.Value?.BodyStorage ?? new MessagingBodyStorageOptions();
        _rootPrefix = string.IsNullOrWhiteSpace(storageOptions.RootPrefix)
            ? "messaging"
            : storageOptions.RootPrefix.Trim().Trim('/');
    }

    public async Task<MessagingBodyReference> StoreAsync(
        string channel,
        Guid messageId,
        string slug,
        string content,
        string contentType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            throw new ArgumentException("Channel must be provided.", nameof(channel));
        }

        var sanitizedSlug = SanitizeSlug(slug);
        var utcNow = DateTimeOffset.UtcNow;
        var yearSegment = utcNow.Year.ToString("0000", CultureInfo.InvariantCulture);
        var monthSegment = utcNow.Month.ToString("00", CultureInfo.InvariantCulture);
        var channelSegment = channel.Trim().ToLowerInvariant();
        var fileName = $"{messageId:N}-{sanitizedSlug}.html";

        var blobPath = string.Join(
            '/',
            _rootPrefix,
            channelSegment,
            yearSegment,
            monthSegment,
            fileName);

        await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var bytes = Encoding.UTF8.GetBytes(content);
        var blobClient = _container.GetBlobClient(blobPath);
        var headers = new BlobHttpHeaders { ContentType = contentType };
        await using var stream = new MemoryStream(bytes);
        await blobClient.UploadAsync(stream, new BlobUploadOptions { HttpHeaders = headers }, cancellationToken);

        var checksum = Convert.ToHexString(SHA256.HashData(bytes));

        return new MessagingBodyReference
        {
            BlobPath = blobPath,
            ContentType = contentType,
            SizeInBytes = bytes.LongLength,
            Checksum = checksum
        };
    }

    private static string SanitizeSlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return "message";
        }

        var builder = new StringBuilder();
        foreach (var character in slug.ToLowerInvariant())
        {
            if ((character >= 'a' && character <= 'z') ||
                (character >= '0' && character <= '9'))
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var sanitized = builder.ToString().Trim('-');
        if (string.IsNullOrEmpty(sanitized))
        {
            return "message";
        }

        return sanitized.Length <= 40 ? sanitized : sanitized[..40];
    }
}
