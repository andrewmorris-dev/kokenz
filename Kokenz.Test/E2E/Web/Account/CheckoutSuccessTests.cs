using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public sealed class CheckoutSuccessTests
{
    private const string StripeWebhookSecret = "whsec_test";
    private const string FamilyMonthlyPriceId = "price_test_family_monthly";
    private readonly PlaywrightAppFixture _fixture;

    public CheckoutSuccessTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C35")]
    public async Task CheckoutSuccessActivatesAccessAndAllowsLogin()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        var subscriptionId = $"sub_test_{Guid.NewGuid():N}";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
 
         var page = await context.NewPageAsync();

        // Post-auth must route through /profiles before entering /app. Start listening early so we don't miss
        // fast auto-selection redirects.
        var profilesUrlTask = page.WaitForURLAsync("**/profiles**", new PageWaitForURLOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60000
        });
        // Seed plan selection via query parameters so checkout is deterministic even if the pricing selector
        // is not hydrated yet (static SSR / prerender scenarios).
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Register?plan=family&interval=monthly");
        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", password);
        await page.FillAsync("input[id='Input.ConfirmPassword']", password);
        var checkoutRequestTask = page.WaitForRequestAsync("**/Account/CheckoutComplete**");
        var profileSelectTask = page.WaitForRequestAsync(request =>
            request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase)
            && request.Url.Contains("/api/gateway/profiles/select", StringComparison.OrdinalIgnoreCase));
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        try
        {
            await page.WaitForURLAsync("**/Account/Activate**", new PageWaitForURLOptions
            {
                Timeout = 5000
            });
            await page.ClickAsync("button:has-text(\"Continue to payment\")");
        }
        catch (TimeoutException)
        {
            // Auto checkout may skip the activation step.
        }

        var checkoutRequest = await checkoutRequestTask;
        var sessionId = GetQueryValue(checkoutRequest.Url, "session_id");
        sessionId.ShouldNotBeNullOrWhiteSpace();

        using var apiHandler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var apiClient = new HttpClient(apiHandler)
        {
            BaseAddress = new Uri(baseUrl)
        };

        var userId = await GetUserIdAsync(apiClient, email);
        var customerId = $"cus_test_{userId:N}";
        var periodStart = DateTimeOffset.UtcNow.AddDays(-1);
        var periodEnd = DateTimeOffset.UtcNow.AddDays(29);

        var checkoutPayload = BuildCheckoutSessionWebhookPayload(
            $"evt_{Guid.NewGuid():N}",
            sessionId,
            customerId,
            userId);
        await PostStripeWebhookAsync(apiClient, checkoutPayload);

        var subscriptionPayload = BuildSubscriptionWebhookPayloadWithItemPeriod(
            $"evt_{Guid.NewGuid():N}",
            subscriptionId,
            customerId,
            "active",
            periodStart,
            periodEnd,
        FamilyMonthlyPriceId);
        await PostStripeWebhookAsync(apiClient, subscriptionPayload);

        // After checkout completion the user should be routed through /profiles to establish a device session.
        await profilesUrlTask;

        // The profiles page should then select (auto-select for single default profile) and redirect to /app.
        _ = await profileSelectTask;
        await page.WaitForURLAsync("**/app**");
    }

    private static string BuildCheckoutSessionWebhookPayload(
        string eventId,
        string sessionId,
        string customerId,
        Guid userId)
    {
        return $$"""
{
  "id": "{{eventId}}",
  "type": "checkout.session.completed",
  "data": {
    "object": {
      "id": "{{sessionId}}",
      "customer": "{{customerId}}",
      "client_reference_id": "{{userId:D}}",
      "metadata": {
        "user_id": "{{userId:D}}"
      }
    }
  }
}
""";
    }

    private static string BuildSubscriptionWebhookPayloadWithItemPeriod(
        string eventId,
        string subscriptionId,
        string customerId,
        string status,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        string priceId)
    {
        return $$"""
{
  "id": "{{eventId}}",
  "type": "customer.subscription.created",
  "data": {
    "object": {
      "id": "{{subscriptionId}}",
      "customer": "{{customerId}}",
      "status": "{{status}}",
      "canceled_at": null,
      "items": {
        "data": [
          {
            "current_period_start": {{periodStart.ToUnixTimeSeconds()}},
            "current_period_end": {{periodEnd.ToUnixTimeSeconds()}},
            "price": {
              "id": "{{priceId}}"
            }
          }
        ]
      }
    }
  }
}
""";
    }

    private static async Task<Guid> GetUserIdAsync(HttpClient client, string email)
    {
        var newEmail = $"new-{Guid.NewGuid():N}@kokenz.local";
        var response = await client.GetAsync(
            $"/__tests/change-email-token?email={Uri.EscapeDataString(email)}&newEmail={Uri.EscapeDataString(newEmail)}");
        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());

        var payload = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(payload);
        var userIdText = document.RootElement.GetProperty("userId").GetString();
        userIdText.ShouldNotBeNullOrWhiteSpace();
        return Guid.Parse(userIdText!);
    }

    private static async Task PostStripeWebhookAsync(HttpClient client, string payload)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signature = BuildStripeSignatureHeader(StripeWebhookSecret, timestamp, payload);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/billing/webhooks/stripe");
        request.Headers.Add("Stripe-Signature", signature);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());
    }

    private static string BuildStripeSignatureHeader(string secret, long timestamp, string payload)
    {
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
        var signature = Convert.ToHexString(hash).ToLowerInvariant();
        return $"t={timestamp},v1={signature}";
    }

    private static string GetQueryValue(string url, string key)
    {
        var uri = new Uri(url);
        var query = QueryHelpers.ParseQuery(uri.Query);
        return query.TryGetValue(key, out var value) ? value.ToString() : string.Empty;
    }

}
