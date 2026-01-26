using System.Net;
using System.Text;
using Kokenz.Web.Modules.Messaging.Templates;
using Kokenz.Web.Modules.Messaging.Templates.Models;

namespace Kokenz.Web.Modules.Messaging.Services;

public interface IEmailComposer
{
    Task<EmailContent> ComposeEmailConfirmationAsync(EmailConfirmationTemplateModel model, CancellationToken cancellationToken);

    Task<EmailContent> ComposePasswordResetLinkAsync(PasswordResetLinkTemplateModel model, CancellationToken cancellationToken);

    Task<EmailContent> ComposePasswordResetCodeAsync(PasswordResetCodeTemplateModel model, CancellationToken cancellationToken);

    Task<EmailContent> ComposeWelcomeEmailAsync(WelcomeEmailTemplateModel model, CancellationToken cancellationToken);

    Task<EmailContent> ComposeParentPinResetAsync(ParentPinResetTemplateModel model, CancellationToken cancellationToken);

    Task<EmailContent> ComposeParentPinResetCompletedAsync(ParentPinResetCompletedTemplateModel model, CancellationToken cancellationToken);
}

public sealed class EmailComposer(IEmailTemplateRenderer renderer, IEmailLayoutService layoutService) : IEmailComposer
{
    public async Task<EmailContent> ComposeEmailConfirmationAsync(EmailConfirmationTemplateModel model, CancellationToken cancellationToken)
    {
        var body = await renderer.RenderAsync<EmailConfirmationBody, EmailConfirmationTemplateModel>(model, cancellationToken);
        var html = await layoutService.ApplyLayoutAsync(body, cancellationToken);
        var text = $"Confirm your email address: {model.ConfirmationUrl}";
        return BuildContent(MessagingTemplateKeys.EmailConfirmation, "Confirm your email", html, text);
    }

    public async Task<EmailContent> ComposePasswordResetLinkAsync(PasswordResetLinkTemplateModel model, CancellationToken cancellationToken)
    {
        var body = await renderer.RenderAsync<PasswordResetLinkBody, PasswordResetLinkTemplateModel>(model, cancellationToken);
        var html = await layoutService.ApplyLayoutAsync(body, cancellationToken);
        var text = $"Reset your password: {model.ResetUrl}";
        return BuildContent(MessagingTemplateKeys.PasswordResetLink, "Reset your password", html, text);
    }

    public async Task<EmailContent> ComposePasswordResetCodeAsync(PasswordResetCodeTemplateModel model, CancellationToken cancellationToken)
    {
        var body = await renderer.RenderAsync<PasswordResetCodeBody, PasswordResetCodeTemplateModel>(model, cancellationToken);
        var html = await layoutService.ApplyLayoutAsync(body, cancellationToken);
        var text = $"Your password reset code: {model.ResetCode}";
        return BuildContent(MessagingTemplateKeys.PasswordResetCode, "Your password reset code", html, text);
    }

    public async Task<EmailContent> ComposeWelcomeEmailAsync(WelcomeEmailTemplateModel model, CancellationToken cancellationToken)
    {
        var body = await renderer.RenderAsync<WelcomeEmailBody, WelcomeEmailTemplateModel>(model, cancellationToken);
        var html = await layoutService.ApplyLayoutAsync(body, cancellationToken);
        var text = "Welcome to Kokenz. We are excited to have you here.";
        return BuildContent(MessagingTemplateKeys.WelcomeEmail, "Welcome to Kokenz", html, text);
    }

    public async Task<EmailContent> ComposeParentPinResetAsync(ParentPinResetTemplateModel model, CancellationToken cancellationToken)
    {
        var body = await renderer.RenderAsync<ParentPinResetBody, ParentPinResetTemplateModel>(model, cancellationToken);
        var html = await layoutService.ApplyLayoutAsync(body, cancellationToken);
        var text = $"Your parent PIN reset code: {model.ResetToken}";
        return BuildContent(MessagingTemplateKeys.ParentPinReset, "Reset your parent PIN", html, text);
    }

    public async Task<EmailContent> ComposeParentPinResetCompletedAsync(ParentPinResetCompletedTemplateModel model, CancellationToken cancellationToken)
    {
        var body = await renderer.RenderAsync<ParentPinResetCompletedBody, ParentPinResetCompletedTemplateModel>(model, cancellationToken);
        var html = await layoutService.ApplyLayoutAsync(body, cancellationToken);
        var text = "Your parent PIN has been reset. If this was not you, please contact support immediately.";
        return BuildContent(MessagingTemplateKeys.ParentPinResetCompleted, "Your parent PIN was reset", html, text);
    }

    private static EmailContent BuildContent(string templateKey, string subject, string htmlBody, string? textBody)
    {
        var previewSource = string.IsNullOrWhiteSpace(textBody) ? StripHtml(htmlBody) : textBody;
        var preview = BuildPreview(previewSource);
        return new EmailContent(templateKey, subject, htmlBody, textBody, preview);
    }

    private static string BuildPreview(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        var normalized = content.ReplaceLineEndings(" ").Trim();
        return normalized.Length <= 200 ? normalized : normalized[..200];
    }

    private static string StripHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(html.Length);
        var insideTag = false;

        foreach (var character in html)
        {
            if (character == '<')
            {
                insideTag = true;
                continue;
            }

            if (character == '>')
            {
                insideTag = false;
                continue;
            }

            if (!insideTag)
            {
                builder.Append(character);
            }
        }

        return WebUtility.HtmlDecode(builder.ToString());
    }
}
