using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Modules.Messaging.Providers.Email;

/// <summary>
/// Stub sender used when outbound email delivery is disabled.
/// </summary>
public sealed class TestEmailSender(ILogger<TestEmailSender> logger) : IEmailSender
{
    public Task<EmailSendResult> SendAsync(EmailSendRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Test email sender skipped delivery to {Recipient}. Subject: {Subject}",
                request.ToEmailAddress,
                request.Subject);
        }

        var result = new EmailSendResult
        {
            ProviderMessageIdentifier = $"test-{Guid.NewGuid():N}",
            SubmittedAt = DateTimeOffset.UtcNow
        };

        return Task.FromResult(result);
    }
}
