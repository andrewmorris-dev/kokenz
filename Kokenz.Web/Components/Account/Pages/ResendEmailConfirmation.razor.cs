using System.ComponentModel.DataAnnotations;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Web.Components.Account.Pages;

public class ResendEmailConfirmationPageComponent : ComponentBase
{
    private const string DefaultMessage = "Verification email sent. Please check your email.";

    [Inject]
    protected IResendEmailConfirmationPageService ResendEmailConfirmationPageService { get; set; } = null!;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = null!;

    protected string? Message { get; private set; }

    [SupplyParameterFromForm]
    protected InputModel Input { get; set; } = default!;

    protected override void OnInitialized()
    {
        Input ??= new InputModel();
    }

    protected async Task OnValidSubmitAsync()
    {
        var result = await ResendEmailConfirmationPageService.
            SendAsync(Input.Email, NavigationManager.BaseUri, CancellationToken.None);

        if (!result.IsSuccess)
        {
            Message = ResolveProblemMessage(result.Problem);
            return;
        }

        Message = result.Value?.Message ?? DefaultMessage;
    }

    private static string ResolveProblemMessage(ResultProblem? problem)
    {
        if (problem?.Errors is { } errors)
        {
            if (errors.TryGetValue(nameof(InputModel.Email), out var emailErrors) && emailErrors.Length > 0)
            {
                return emailErrors[0];
            }

            if (errors.TryGetValue("BaseUrl", out var baseUrlErrors) && baseUrlErrors.Length > 0)
            {
                return baseUrlErrors[0];
            }

            foreach (var entry in errors)
            {
                if (entry.Value is { Length: > 0 })
                {
                    foreach (var message in entry.Value)
                    {
                        if (!string.IsNullOrWhiteSpace(message))
                        {
                            return message;
                        }
                    }
                }
            }
        }

        return problem?.Detail ?? problem?.Title ?? "Unable to resend confirmation email.";
    }

    protected sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";
    }
}
