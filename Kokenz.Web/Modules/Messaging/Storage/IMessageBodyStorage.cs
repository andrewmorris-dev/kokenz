namespace Kokenz.Web.Modules.Messaging.Storage;

/// <summary>
/// Represents a stored message body reference.
/// </summary>
public sealed class MessagingBodyReference
{
    public string BlobPath { get; init; } = string.Empty;
    public string ContentType { get; init; } = "text/html";
    public long SizeInBytes { get; init; }
    public string Checksum { get; init; } = string.Empty;
}

public interface IMessageBodyStorage
{
    Task<MessagingBodyReference> StoreAsync(
        string channel,
        Guid messageId,
        string slug,
        string content,
        string contentType,
        CancellationToken cancellationToken);
}
