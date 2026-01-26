namespace Kokenz.Web.Modules.Messaging.Providers.Email;

/// <summary>
/// Describes the outcome of a request to send an email message.
/// </summary>
public sealed class EmailSendResult
{
    public string ProviderMessageIdentifier { get; init; } = string.Empty;

    public DateTimeOffset SubmittedAt { get; init; }
}
