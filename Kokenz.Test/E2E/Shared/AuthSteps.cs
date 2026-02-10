using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Shared;

public static class AuthSteps
{
    private const string ManageUrlPattern = "**/Account/Manage**";
    private const string LoginUrlPattern = "**/Account/Login**";
    private const string ManagePhoneSelector = "input[id='Input.PhoneNumber']";
    private const string ProfilesUrlPattern = "**/profiles**";
    private const string ProfileSelectionFormSelector = "form[action=\"/api/gateway/profiles/select\"]";
    private const string DefaultPin = "1234";

    public static async Task RegisterAsync(IPage page, string baseUrl, string email, string password)
    {
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(
            page,
            $"{baseUrl}/Account/Register?ReturnUrl={Uri.EscapeDataString("/Account/Manage")}");

        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", password);
        await page.FillAsync("input[id='Input.ConfirmPassword']", password);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        await WaitForManageAsync(page, baseUrl, email);
    }

    public static async Task LoginAsync(IPage page, string baseUrl, string email, string password)
    {
        await NavigateToLoginAsync(page, baseUrl, "/Account/Manage");
        await SubmitLoginAsync(page, email, password, rememberMe: false);

        await WaitForManageAsync(page, baseUrl, email);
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

    public static async Task EnsureProfileSelectedAsync(IPage page, string baseUrl, string email, string pin = DefaultPin)
    {
        ArgumentNullException.ThrowIfNull(page);

        var deadline = DateTimeOffset.UtcNow.AddMinutes(1);

        while (true)
        {
            var remaining = deadline - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            var url = page.Url;

            if (url.Contains("/profiles", StringComparison.OrdinalIgnoreCase))
            {
                await E2EWaiters.WaitForAppReadyAsync(page, remaining);

                // Auto-select can navigate away from /profiles almost immediately. If the auto-select form is present,
                // prefer to wait for the redirect instead of fighting with the UI.
                var autoSelectForm = page.Locator("#auto-profile-select-form");
                if (await autoSelectForm.CountAsync() > 0)
                {
                    try
                    {
                        var navTimeoutMs = (float)Math.Min(15_000, remaining.TotalMilliseconds);
                        await page.WaitForURLAsync(
                            new Regex("^(?!.*\\/profiles\\b).*$", RegexOptions.IgnoreCase),
                            new PageWaitForURLOptions
                            {
                                WaitUntil = WaitUntilState.Load,
                                Timeout = navTimeoutMs
                            });

                        await E2EWaiters.WaitForAppReadyAsync(page, remaining);
                        return;
                    }
                    catch (TimeoutException)
                    {
                        // Fall back to the manual selection UI.
                    }
                }

                var profileForm = page.Locator(ProfileSelectionFormSelector);
                if (await profileForm.CountAsync() == 0)
                {
                    var createButton = page.Locator("button:has-text(\"Create profile\")").First;
                        if (await createButton.CountAsync() == 0)
                        {
                            // The page may still be transitioning. Either a selection form appears, or we redirect away.
                        var waitForRedirectNavigation = page.WaitForURLAsync(
                            new Regex("^(?!.*\\/profiles\\b).*$", RegexOptions.IgnoreCase),
                            new PageWaitForURLOptions
                            {
                                WaitUntil = WaitUntilState.Load,
                                Timeout = 15000
                            });
                        var waitForForm = profileForm.WaitForAsync(new LocatorWaitForOptions
                        {
                            Timeout = 15000
                        });

                        var completedFormOrRedirect = await Task.WhenAny(waitForRedirectNavigation, waitForForm);
                        if (completedFormOrRedirect == waitForRedirectNavigation)
                        {
                            _ = waitForForm.ContinueWith(
                                task => _ = task.Exception,
                                TaskContinuationOptions.OnlyOnFaulted);
                            await waitForRedirectNavigation;
                            await E2EWaiters.WaitForAppReadyAsync(page, remaining);
                            return;
                        }

                        _ = waitForRedirectNavigation.ContinueWith(
                            task => _ = task.Exception,
                            TaskContinuationOptions.OnlyOnFaulted);
                        await waitForForm;
                    }
                    else
                    {
                        await createButton.ClickAsync();

                        var createDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Create profile\")");
                        await createDialog.WaitForAsync();
                        await createDialog.Locator("input.form-control").FillAsync("Parent");
                        await createDialog.Locator("select.form-select").SelectOptionAsync(new[] { "Parent" });
                        await createDialog.Locator("button:has-text(\"Create profile\")").ClickAsync();
                        await createDialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

                        try
                        {
                            await profileForm.WaitForAsync();
                        }
                        catch (TimeoutException ex)
                        {
                            var title = await page.TitleAsync();
                            string? bodySnippet = null;
                            try
                            {
                                var body = await page.Locator("body").InnerTextAsync();
                                if (!string.IsNullOrWhiteSpace(body))
                                {
                                    body = body.Trim();
                                    bodySnippet = body.Length <= 2000 ? body : body[..2000];
                                }
                            }
                            catch
                            {
                            }

                            throw new TimeoutException(
                                $"Timed out waiting for profiles list after creating the first profile. Url={page.Url}, Title={title}, Body={bodySnippet}.",
                                ex);
                        }
                    }
                }

                var profileCard = page.Locator($"{ProfileSelectionFormSelector} button:has(img)").First;

                // Profile selection has 2 valid UX flows:
                // - RequiresPin=false: submit form and navigate away from /profiles.
                // - RequiresPin=true: open the PIN dialog and submit from there.
                var pinDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Enter PIN\")");
                var waitForPinDialog = pinDialog.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 15000
                });
                var waitForSelectionNavigation = page.WaitForURLAsync(
                    new Regex("^(?!.*\\/profiles\\b).*$", RegexOptions.IgnoreCase),
                    new PageWaitForURLOptions
                    {
                        WaitUntil = WaitUntilState.Load,
                        Timeout = 15000
                    });

                await profileCard.ClickAsync();

                var completed = await Task.WhenAny(waitForPinDialog, waitForSelectionNavigation);
                if (completed == waitForSelectionNavigation)
                {
                    _ = waitForPinDialog.ContinueWith(task => _ = task.Exception, TaskContinuationOptions.OnlyOnFaulted);
                    await waitForSelectionNavigation;
                    await E2EWaiters.WaitForAppReadyAsync(page, remaining);
                    return;
                }

                _ = waitForSelectionNavigation.ContinueWith(task => _ = task.Exception, TaskContinuationOptions.OnlyOnFaulted);
                await waitForPinDialog;

                await pinDialog.Locator("button:has-text(\"Forgot PIN?\")").ClickAsync();

        var resetDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Reset PIN\")");
        await resetDialog.WaitForAsync();

        await resetDialog.Locator("input[type='email']").FillAsync(email);
        await resetDialog.Locator("button:has-text(\"Send reset code\")").ClickAsync();

        var tokenInput = resetDialog.Locator("input[placeholder=\"Enter the code from your email\"]");
        await tokenInput.WaitForAsync();

        var token = await GetParentPinResetTokenAsync(baseUrl, email);
        await tokenInput.FillAsync(token);

        await resetDialog.Locator("input[placeholder=\"4 or 6 digits\"]").FillAsync(pin);
        await resetDialog.Locator("button:has-text(\"Reset PIN\")").ClickAsync();
        await resetDialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        // Select profile with the newly-set PIN.
        await profileCard.ClickAsync();
        pinDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Enter PIN\")");
        await pinDialog.WaitForAsync();
        await pinDialog.Locator("input[name='pin']").FillAsync(pin);

        await page.RunAndWaitForNavigationAsync(async () =>
            {
                await pinDialog.Locator("button[type='submit']:has-text(\"Continue\")").ClickAsync();
            },
            new PageRunAndWaitForNavigationOptions
            {
                WaitUntil = WaitUntilState.Load,
                Timeout = 15000
            });

        await E2EWaiters.WaitForAppReadyAsync(page, TimeSpan.FromSeconds(60));
                return;
            }

            // If we are no longer on /profiles, selection likely already happened (auto-select) or this flow returns to a
            // public page. Avoid hanging tests on an intermediate URL we may have already passed through.
            if (!url.Contains("/Account/", StringComparison.OrdinalIgnoreCase)
                || url.Contains("/Account/Manage", StringComparison.OrdinalIgnoreCase))
            {
                await E2EWaiters.WaitForAppReadyAsync(page, remaining);
                return;
            }

            await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
            await page.WaitForTimeoutAsync(250);
        }

        var finalTitle = await page.TitleAsync();
        throw new TimeoutException($"Timed out waiting for profile selection flow. Url={page.Url}, Title={finalTitle}.");
    }

    public static async Task SetParentPinAsync(string baseUrl, string email, string pin = DefaultPin)
    {
        var token = await GetParentPinResetTokenAsync(baseUrl, email);

        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };

        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        var payload = new
        {
            email,
            token,
            newPin = pin
        };

        using var response = await client.PostAsJsonAsync($"{baseUrl}/api/auth/profiles/parent/pin/confirm", payload);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Setting parent PIN failed for {email}. Status={(int)response.StatusCode} {response.StatusCode}. Body={body}");
        }
    }

    private static async Task WaitForManageAsync(IPage page, string baseUrl, string email)
    {
        await EnsureProfileSelectedAsync(page, baseUrl, email, DefaultPin);

        await page.WaitForURLAsync(ManageUrlPattern, new PageWaitForURLOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60000
        });

        await E2EWaiters.WaitForAppReadyAsync(page, TimeSpan.FromSeconds(60));

        try
        {
            await page.Locator(ManagePhoneSelector).WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 60000
            });
        }
        catch (TimeoutException ex)
        {
            var title = await page.TitleAsync();
            string? bodySnippet = null;
            try
            {
                var body = await page.Locator("body").InnerTextAsync();
                if (!string.IsNullOrWhiteSpace(body))
                {
                    body = body.Trim();
                    bodySnippet = body.Length <= 2000 ? body : body[..2000];
                }
            }
            catch
            {
                // Ignore diagnostic failures so we still throw the original timeout.
            }

            throw new TimeoutException(
                $"Timed out waiting for /Account/Manage to render. Url={page.Url}, Title={title}, Body={bodySnippet}.",
                ex);
        }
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

    private static async Task<string> GetParentPinResetTokenAsync(string baseUrl, string email)
    {
        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        var url = $"{baseUrl}/__tests/parent-pin-reset-token?email={Uri.EscapeDataString(email)}";
        using var response = await client.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Parent PIN reset token request failed for {email}.");
        }

        var token = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException($"Parent PIN reset token missing for {email}.");
        }

        return token.Trim();
    }
}
