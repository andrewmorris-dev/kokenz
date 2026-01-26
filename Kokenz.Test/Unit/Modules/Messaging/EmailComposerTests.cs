using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Modules.Messaging.Templates.Models;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Test.Unit.Modules.Messaging;

public sealed class EmailComposerTests
{
    private readonly EmailComposer _composer = new(new FakeTemplateRenderer(), new FakeLayoutService());

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ComposeEmailConfirmationAsync_BuildsExpectedContent()
    {
        var model = new EmailConfirmationTemplateModel("https://example.com/confirm");

        var content = await _composer.ComposeEmailConfirmationAsync(model, CancellationToken.None);

        content.TemplateKey.ShouldBe(MessagingTemplateKeys.EmailConfirmation);
        content.Subject.ShouldBe("Confirm your email");
        content.TextBody.ShouldBe($"Confirm your email address: {model.ConfirmationUrl}");
        content.HtmlBody.ShouldContain("EmailConfirmationBody");
        content.HtmlBody.ShouldStartWith("<layout>");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ComposePasswordResetLinkAsync_BuildsExpectedContent()
    {
        var model = new PasswordResetLinkTemplateModel("https://example.com/reset");

        var content = await _composer.ComposePasswordResetLinkAsync(model, CancellationToken.None);

        content.TemplateKey.ShouldBe(MessagingTemplateKeys.PasswordResetLink);
        content.Subject.ShouldBe("Reset your password");
        content.TextBody.ShouldBe($"Reset your password: {model.ResetUrl}");
        content.HtmlBody.ShouldContain("PasswordResetLinkBody");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ComposePasswordResetCodeAsync_BuildsExpectedContent()
    {
        var model = new PasswordResetCodeTemplateModel("123456");

        var content = await _composer.ComposePasswordResetCodeAsync(model, CancellationToken.None);

        content.TemplateKey.ShouldBe(MessagingTemplateKeys.PasswordResetCode);
        content.Subject.ShouldBe("Your password reset code");
        content.TextBody.ShouldBe($"Your password reset code: {model.ResetCode}");
        content.HtmlBody.ShouldContain("PasswordResetCodeBody");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ComposeWelcomeEmailAsync_BuildsExpectedContent()
    {
        var model = new WelcomeEmailTemplateModel("hello@kokenz.com");

        var content = await _composer.ComposeWelcomeEmailAsync(model, CancellationToken.None);

        content.TemplateKey.ShouldBe(MessagingTemplateKeys.WelcomeEmail);
        content.Subject.ShouldBe("Welcome to Kokenz");
        content.TextBody.ShouldBe("Welcome to Kokenz. We are excited to have you here.");
        content.HtmlBody.ShouldContain("WelcomeEmailBody");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ComposeParentPinResetAsync_BuildsExpectedContent()
    {
        var model = new ParentPinResetTemplateModel("654321");

        var content = await _composer.ComposeParentPinResetAsync(model, CancellationToken.None);

        content.TemplateKey.ShouldBe(MessagingTemplateKeys.ParentPinReset);
        content.Subject.ShouldBe("Reset your parent PIN");
        content.TextBody.ShouldBe($"Your parent PIN reset code: {model.ResetToken}");
        content.HtmlBody.ShouldContain("ParentPinResetBody");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ComposeParentPinResetCompletedAsync_BuildsExpectedContent()
    {
        var content = await _composer.ComposeParentPinResetCompletedAsync(
            new ParentPinResetCompletedTemplateModel(),
            CancellationToken.None);

        content.TemplateKey.ShouldBe(MessagingTemplateKeys.ParentPinResetCompleted);
        content.Subject.ShouldBe("Your parent PIN was reset");
        content.TextBody.ShouldBe("Your parent PIN has been reset. If this was not you, please contact support immediately.");
        content.HtmlBody.ShouldContain("ParentPinResetCompletedBody");
    }

    private sealed class FakeTemplateRenderer : IEmailTemplateRenderer
    {
        public Task<string> RenderAsync<TComponent, TModel>(TModel model, CancellationToken cancellationToken)
            where TComponent : IComponent =>
            Task.FromResult($"<body>{typeof(TComponent).Name}</body>");

        public Task<string> RenderAsync<TComponent>(
            IReadOnlyDictionary<string, object?> parameters,
            CancellationToken cancellationToken)
            where TComponent : IComponent =>
            Task.FromResult($"<body>{typeof(TComponent).Name}</body>");
    }

    private sealed class FakeLayoutService : IEmailLayoutService
    {
        public Task<string> ApplyLayoutAsync(string bodyHtml, CancellationToken cancellationToken) =>
            Task.FromResult($"<layout>{bodyHtml}</layout>");
    }
}
