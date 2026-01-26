namespace Kokenz.Web.Modules.Messaging.Providers.Email;

/// <summary>
/// Defines the contract for components that can send email messages through an external provider.
/// </summary>
public interface IEmailSender
{
    Task<EmailSendResult> SendAsync(EmailSendRequest request, CancellationToken cancellationToken);
}
