namespace Kokenz.Web.Modules.Messaging.Services;

public sealed record EmailContent(
    string TemplateKey,
    string Subject,
    string HtmlBody,
    string? TextBody,
    string Preview);

public static class MessagingTemplateKeys
{
    public const string EmailConfirmation = "messaging.emails.confirmation";
    public const string PasswordResetLink = "messaging.emails.password-reset-link";
    public const string PasswordResetCode = "messaging.emails.password-reset-code";
    public const string WelcomeEmail = "messaging.emails.welcome";
    public const string ParentPinReset = "messaging.emails.parent-pin-reset";
    public const string ParentPinResetCompleted = "messaging.emails.parent-pin-reset-completed";
}
