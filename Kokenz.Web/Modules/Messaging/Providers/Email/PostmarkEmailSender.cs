using System.Globalization;
using Microsoft.Extensions.Options;
using PostmarkDotNet;
using Kokenz.Web.Modules.Messaging.Options;

namespace Kokenz.Web.Modules.Messaging.Providers.Email;

/// <summary>
/// Sends email messages using the Postmark API.
/// </summary>
public sealed class PostmarkEmailSender : IEmailSender
{
    private readonly MessagingOptions _options;

    public PostmarkEmailSender(IOptions<MessagingOptions> options)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        _options = options.Value ?? new MessagingOptions();
    }

    public async Task<EmailSendResult> SendAsync(EmailSendRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(_options.Postmark.ServerToken))
        {
            throw new InvalidOperationException("Postmark server token is not configured.");
        }

        var fromAddress = ResolveAddress(request.FromEmailAddress, request.FromName, _options.Email.FromEmailAddress, _options.Email.FromName);
        var toAddress = ResolveAddress(request.ToEmailAddress, request.ToName, fallbackAddress: null, fallbackName: null);
        var replyToAddress = ResolveAddress(request.ReplyToEmailAddress, request.ReplyToName, _options.Email.ReplyToEmailAddress, _options.Email.ReplyToName);
        var messageStream = string.IsNullOrWhiteSpace(request.MessageStream) ? _options.Postmark.MessageStream : request.MessageStream;

        var postmarkMessage = new PostmarkMessage
        {
            From = fromAddress ?? throw new InvalidOperationException("A from address must be provided for Postmark messages."),
            To = toAddress ?? throw new InvalidOperationException("A recipient address must be provided for Postmark messages."),
            Subject = request.Subject,
            HtmlBody = request.HtmlBody,
            TextBody = request.TextBody,
            TrackOpens = request.TrackOpens,
            ReplyTo = replyToAddress,
            Tag = string.IsNullOrWhiteSpace(request.Tag) ? null : request.Tag,
            MessageStream = string.IsNullOrWhiteSpace(messageStream) ? null : messageStream
        };

        if (request.Metadata is { Count: > 0 })
        {
            postmarkMessage.Metadata = new Dictionary<string, string>(request.Metadata);
        }

        var client = new PostmarkClient(_options.Postmark.ServerToken);
        cancellationToken.ThrowIfCancellationRequested();
        var response = await client.SendMessageAsync(postmarkMessage);

        if (response.Status != PostmarkStatus.Success)
        {
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"Postmark rejected the message with status '{response.Status}' ({response.ErrorCode}): {response.Message}");
            throw new InvalidOperationException(message);
        }

        return new EmailSendResult
        {
            ProviderMessageIdentifier = response.MessageID.ToString(),
            SubmittedAt = DateTimeOffset.UtcNow
        };
    }

    private static string? ResolveAddress(
        string? preferredAddress,
        string? preferredName,
        string? fallbackAddress,
        string? fallbackName)
    {
        var address = string.IsNullOrWhiteSpace(preferredAddress) ? fallbackAddress : preferredAddress;
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        var name = string.IsNullOrWhiteSpace(preferredName) ? fallbackName : preferredName;
        return string.IsNullOrWhiteSpace(name) ? address : $"{name} <{address}>";
    }
}
