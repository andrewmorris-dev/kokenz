namespace Kokenz.Web.Modules.Messaging.Templates.Models;

public sealed record EmailConfirmationTemplateModel(string ConfirmationUrl);

public sealed record PasswordResetLinkTemplateModel(string ResetUrl);

public sealed record PasswordResetCodeTemplateModel(string ResetCode);

public sealed record WelcomeEmailTemplateModel(string EmailAddress);

public sealed record ParentPinResetTemplateModel(string ResetToken);

public sealed record ParentPinResetCompletedTemplateModel
{
    public static readonly ParentPinResetCompletedTemplateModel Instance = new();
}
