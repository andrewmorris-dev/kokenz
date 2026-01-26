using System.Text.Json;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Shared;

public static class AuthSteps
{
    private const string ManageUrlPattern = "**/Account/Manage**";
    private const string LoginUrlPattern = "**/Account/Login**";
    private const string ManagePhoneSelector = "input[id='Input.PhoneNumber']";

    public static async Task RegisterAsync(IPage page, string baseUrl, string email, string password)
    {
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Register");

        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", password);
        await page.FillAsync("input[id='Input.ConfirmPassword']", password);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        await WaitForManageAsync(page);
    }

    public static async Task LoginAsync(IPage page, string baseUrl, string email, string password)
    {
        await NavigateToLoginAsync(page, baseUrl);
        await SubmitLoginAsync(page, email, password, rememberMe: false);

        await WaitForManageAsync(page);
    }

    public static async Task NavigateToLoginAsync(IPage page, string baseUrl, string? returnUrl = null)
    {
        var loginUrl = string.IsNullOrWhiteSpace(returnUrl)
            ? $"{baseUrl}/Account/Login"
            : $"{baseUrl}/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}";

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, loginUrl);
    }

    public static async Task SubmitLoginAsync(IPage page, string email, string password, bool rememberMe)
    {
        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", password);

        if (rememberMe)
        {
            var rememberMeLocator = page.Locator("form:has(input[id='Input.Password']) input[type='checkbox']");
            await rememberMeLocator.EvaluateAsync(
                "el => { el.checked = true; el.dispatchEvent(new Event('change', { bubbles: true })); }");
        }

        await page.ClickAsync("form:has(input[id='Input.Password']) button[type=submit]");
    }

    private static async Task WaitForManageAsync(IPage page)
    {
        try
        {
            await page.WaitForURLAsync(ManageUrlPattern, new PageWaitForURLOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 15000
            });
        }
        catch (TimeoutException)
        {
            // SPA navigations may not trigger a full page load.
        }

        await page.Locator(ManagePhoneSelector).WaitForAsync();
    }

    public static async Task LogoutAsync(IPage page)
    {
        await page.ClickAsync("form[action=\"Account/Logout\"] button[type=submit]");
        await page.WaitForURLAsync(LoginUrlPattern);
    }

    public static async Task StartExternalLoginAsync(
        IPage page,
        string baseUrl,
        string provider,
        string? email,
        string? returnUrl = null,
        bool includeEmail = true,
        string? providerKey = null,
        string? planKey = null,
        string? planInterval = null,
        string? planPriceId = null)
    {
        var url = $"{baseUrl}/__tests/external-login"
                  + $"?provider={Uri.EscapeDataString(provider)}"
                  + $"&returnUrl={Uri.EscapeDataString(returnUrl ?? "/Account/Manage")}"
                  + $"&includeEmail={(includeEmail ? "true" : "false")}";

        if (!string.IsNullOrWhiteSpace(email))
        {
            url += $"&email={Uri.EscapeDataString(email)}";
        }

        if (!string.IsNullOrWhiteSpace(providerKey))
        {
            url += $"&providerKey={Uri.EscapeDataString(providerKey)}";
        }

        if (!string.IsNullOrWhiteSpace(planKey))
        {
            url += $"&plan={Uri.EscapeDataString(planKey)}";
        }

        if (!string.IsNullOrWhiteSpace(planInterval))
        {
            url += $"&interval={Uri.EscapeDataString(planInterval)}";
        }

        if (!string.IsNullOrWhiteSpace(planPriceId))
        {
            url += $"&priceId={Uri.EscapeDataString(planPriceId)}";
        }

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, url);
    }

    public static async Task StartLinkExternalLoginAsync(
        IPage page,
        string baseUrl,
        string provider,
        string? email,
        bool includeEmail = true,
        string? providerKey = null)
    {
        var url = $"{baseUrl}/__tests/link-external-login"
                  + $"?provider={Uri.EscapeDataString(provider)}"
                  + $"&includeEmail={(includeEmail ? "true" : "false")}";

        if (!string.IsNullOrWhiteSpace(email))
        {
            url += $"&email={Uri.EscapeDataString(email)}";
        }

        if (!string.IsNullOrWhiteSpace(providerKey))
        {
            url += $"&providerKey={Uri.EscapeDataString(providerKey)}";
        }

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, url);
    }

    public static async Task CompleteExternalLoginAsync(IPage page, string email)
    {
        await page.Locator("input[id='Input.Email']").WaitForAsync();
        await page.FillAsync("input[id='Input.Email']", email);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");
    }

    public static async Task ConfirmEmailAsync(IAPIRequestContext api, string email)
    {
        var response = await api.GetAsync($"/__tests/confirm-email?email={Uri.EscapeDataString(email)}");

        if (!response.Ok)
        {
            throw new InvalidOperationException($"Confirm email failed for {email}.");
        }
    }

    public static async Task<string> GetPasswordResetCodeAsync(IAPIRequestContext api, string email)
    {
        var response = await api.GetAsync($"/__tests/password-reset-token?email={Uri.EscapeDataString(email)}");

        if (!response.Ok)
        {
            throw new InvalidOperationException($"Password reset token request failed for {email}.");
        }

        var code = await response.TextAsync();
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new InvalidOperationException($"Password reset token missing for {email}.");
        }

        return code.Trim();
    }

    public static async Task<(string UserId, string Code)> GetChangeEmailTokenAsync(
        IAPIRequestContext api,
        string email,
        string newEmail)
    {
        var response = await api.GetAsync(
            $"/__tests/change-email-token?email={Uri.EscapeDataString(email)}&newEmail={Uri.EscapeDataString(newEmail)}");

        if (!response.Ok)
        {
            throw new InvalidOperationException($"Change email token request failed for {email}.");
        }

        var json = await response.TextAsync();
        var payload = JsonSerializer.Deserialize<ChangeEmailTokenResponse>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (payload is null || string.IsNullOrWhiteSpace(payload.UserId) || string.IsNullOrWhiteSpace(payload.Code))
        {
            throw new InvalidOperationException($"Change email token payload missing for {email}.");
        }

        return (payload.UserId, payload.Code);
    }

    private sealed record ChangeEmailTokenResponse(string UserId, string Code);
}
