using System.Text.Json;
using Kokenz.Web.Modules.Messaging.Data;
using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Modules.Messaging.Options;
using Kokenz.Web.Modules.Messaging.Providers.Email;
using Kokenz.Web.Modules.Messaging.Storage;
using Kokenz.Web.Modules.Messaging.Templates.Models;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Messaging.Services;

public sealed record EmailDispatchRequest(
    Guid RequestId,
    string MessageType,
    string RecipientEmail,
    string? RecipientName,
    string? ReplyToEmail,
    string? ReplyToName,
    EmailContent Content,
    object Payload,
    IReadOnlyDictionary<string, string>? Metadata);

public sealed class EmailDispatchService(
    IEmailSender emailSender,
    IMessageBodyStorage bodyStorage,
    IEmailComposer composer,
    IModuleDb db,
    IOptions<MessagingOptions> optionsAccessor,
    ILogger<EmailDispatchService> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string EmailChannel = "email";
    private readonly MessagingOptions _options = optionsAccessor?.Value ?? new MessagingOptions();

    public async Task SendAsync(EmailDispatchRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var existing = await db.MessagingMessages
            .FirstOrDefaultAsync(candidate => candidate.Id == request.RequestId, cancellationToken);

        if (existing is not null && existing.Status.IsTerminal())
        {
            return;
        }

        var content = request.Content;
        var bodyReference = await bodyStorage.StoreAsync(
            channel: EmailChannel,
            messageId: request.RequestId,
            slug: content.Subject,
            content: content.HtmlBody,
            contentType: "text/html",
            cancellationToken: cancellationToken);

        var payloadJson = JsonSerializer.Serialize(request.Payload, request.Payload.GetType(), JsonOptions);
        var metadataJson = request.Metadata is { Count: > 0 }
            ? JsonSerializer.Serialize(request.Metadata, JsonOptions)
            : string.Empty;

        if (existing is null)
        {
            existing = MessagingMessage.CreatePending(
                request.RequestId,
                EmailChannel,
                request.MessageType,
                content.TemplateKey,
                content.Subject,
                request.RecipientEmail,
                request.RecipientName,
                _options.Email.FromEmailAddress,
                _options.Email.FromName,
                request.ReplyToEmail,
                request.ReplyToName,
                bodyReference,
                payloadJson,
                metadataJson,
                content.Preview);
            db.MessagingMessages.Add(existing);
        }
        else
        {
            existing.RefreshContent(content.Subject, bodyReference, payloadJson, metadataJson, content.Preview);
        }

        existing.RecordAttempt();

        try
        {
            var sendRequest = new EmailSendRequest
            {
                FromEmailAddress = _options.Email.FromEmailAddress ?? string.Empty,
                FromName = _options.Email.FromName,
                ToEmailAddress = request.RecipientEmail,
                ToName = request.RecipientName,
                ReplyToEmailAddress = request.ReplyToEmail,
                ReplyToName = request.ReplyToName,
                Subject = content.Subject,
                HtmlBody = content.HtmlBody,
                TextBody = content.TextBody,
                Tag = content.TemplateKey,
                Metadata = request.Metadata
            };

            var result = await emailSender.SendAsync(sendRequest, cancellationToken);
            existing.MarkSubmitted("Postmark", result.ProviderMessageIdentifier, result.SubmittedAt);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            existing.MarkFailed(ex);
            await db.SaveChangesAsync(cancellationToken);
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Failed to send messaging email {MessageType} to {Recipient}.", request.MessageType, request.RecipientEmail);
            }
            throw;
        }
    }

    public async Task SendEmailConfirmationAsync(IOutboxEvent @event, string recipientEmail, string confirmationUrl, CancellationToken cancellationToken)
    {
        var content = await composer.ComposeEmailConfirmationAsync(
            new EmailConfirmationTemplateModel(confirmationUrl),
            cancellationToken);

        var request = new EmailDispatchRequest(
            RequestId: ExtractRequestId(@event),
            MessageType: OutboxEventName.Resolve(@event.GetType()),
            RecipientEmail: recipientEmail,
            RecipientName: null,
            ReplyToEmail: null,
            ReplyToName: null,
            Content: content,
            Payload: @event,
            Metadata: BuildMetadata(@event, content.TemplateKey, recipientEmail));

        await SendAsync(request, cancellationToken);
    }

    public async Task SendPasswordResetLinkAsync(IOutboxEvent @event, string recipientEmail, string resetUrl, CancellationToken cancellationToken)
    {
        var content = await composer.ComposePasswordResetLinkAsync(
            new PasswordResetLinkTemplateModel(resetUrl),
            cancellationToken);

        var request = new EmailDispatchRequest(
            RequestId: ExtractRequestId(@event),
            MessageType: OutboxEventName.Resolve(@event.GetType()),
            RecipientEmail: recipientEmail,
            RecipientName: null,
            ReplyToEmail: null,
            ReplyToName: null,
            Content: content,
            Payload: @event,
            Metadata: BuildMetadata(@event, content.TemplateKey, recipientEmail));

        await SendAsync(request, cancellationToken);
    }

    public async Task SendPasswordResetCodeAsync(IOutboxEvent @event, string recipientEmail, string resetCode, CancellationToken cancellationToken)
    {
        var content = await composer.ComposePasswordResetCodeAsync(
            new PasswordResetCodeTemplateModel(resetCode),
            cancellationToken);

        var request = new EmailDispatchRequest(
            RequestId: ExtractRequestId(@event),
            MessageType: OutboxEventName.Resolve(@event.GetType()),
            RecipientEmail: recipientEmail,
            RecipientName: null,
            ReplyToEmail: null,
            ReplyToName: null,
            Content: content,
            Payload: @event,
            Metadata: BuildMetadata(@event, content.TemplateKey, recipientEmail));

        await SendAsync(request, cancellationToken);
    }

    public async Task SendWelcomeEmailAsync(IOutboxEvent @event, string recipientEmail, CancellationToken cancellationToken)
    {
        var content = await composer.ComposeWelcomeEmailAsync(
            new WelcomeEmailTemplateModel(recipientEmail),
            cancellationToken);

        var request = new EmailDispatchRequest(
            RequestId: ExtractRequestId(@event),
            MessageType: OutboxEventName.Resolve(@event.GetType()),
            RecipientEmail: recipientEmail,
            RecipientName: null,
            ReplyToEmail: null,
            ReplyToName: null,
            Content: content,
            Payload: @event,
            Metadata: BuildMetadata(@event, content.TemplateKey, recipientEmail));

        await SendAsync(request, cancellationToken);
    }

    public async Task SendParentPinResetAsync(IOutboxEvent @event, string recipientEmail, string resetToken, CancellationToken cancellationToken)
    {
        var content = await composer.ComposeParentPinResetAsync(
            new ParentPinResetTemplateModel(resetToken),
            cancellationToken);

        var request = new EmailDispatchRequest(
            RequestId: ExtractRequestId(@event),
            MessageType: OutboxEventName.Resolve(@event.GetType()),
            RecipientEmail: recipientEmail,
            RecipientName: null,
            ReplyToEmail: null,
            ReplyToName: null,
            Content: content,
            Payload: @event,
            Metadata: BuildMetadata(@event, content.TemplateKey, recipientEmail));

        await SendAsync(request, cancellationToken);
    }

    public async Task SendParentPinResetCompletedAsync(IOutboxEvent @event, string recipientEmail, CancellationToken cancellationToken)
    {
        var content = await composer.ComposeParentPinResetCompletedAsync(
            new ParentPinResetCompletedTemplateModel(),
            cancellationToken);

        var request = new EmailDispatchRequest(
            RequestId: ExtractRequestId(@event),
            MessageType: OutboxEventName.Resolve(@event.GetType()),
            RecipientEmail: recipientEmail,
            RecipientName: null,
            ReplyToEmail: null,
            ReplyToName: null,
            Content: content,
            Payload: @event,
            Metadata: BuildMetadata(@event, content.TemplateKey, recipientEmail));

        await SendAsync(request, cancellationToken);
    }

    private static IReadOnlyDictionary<string, string> BuildMetadata(
        IOutboxEvent @event,
        string templateKey,
        string recipientEmail)
    {
        var metadata = new Dictionary<string, string>
        {
            ["template"] = templateKey,
            ["recipient"] = recipientEmail
        };

        if (@event is IEventWithRequestId withRequestId)
        {
            metadata["request_id"] = withRequestId.RequestId.ToString("N");
        }

        return metadata;
    }

    private static Guid ExtractRequestId(IOutboxEvent @event)
    {
        return @event is IEventWithRequestId withRequestId
            ? withRequestId.RequestId
            : Guid.NewGuid();
    }
}
