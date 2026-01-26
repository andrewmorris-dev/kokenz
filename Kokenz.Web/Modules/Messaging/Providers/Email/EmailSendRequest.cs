namespace Kokenz.Web.Modules.Messaging.Providers.Email;

/// <summary>
/// Encapsulates the data required to send an email message through a provider.
/// </summary>
public sealed class EmailSendRequest
{
    public string FromEmailAddress { get; init; } = string.Empty;

    public string? FromName { get; init; }

    public string ToEmailAddress { get; init; } = string.Empty;

    public string? ToName { get; init; }

    public string? ReplyToEmailAddress { get; init; }

    public string? ReplyToName { get; init; }

    public string Subject { get; init; } = string.Empty;

    public string HtmlBody { get; init; } = string.Empty;

    public string? TextBody { get; init; }

    public bool TrackOpens { get; init; } = true;

    public string? Tag { get; init; }

    public string? MessageStream { get; init; }

    public IReadOnlyDictionary<string, string>? Metadata { get; init; }
}
