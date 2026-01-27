using Kokenz.Shared.Results;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Services;
using Kokenz.Web.Shared.Auth.Signup;
using Kokenz.Web.Shared.Billing.Checkout;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class SignupCheckoutService(
    HandlerInvoker handler,
    IBaseUrlResolver baseUrlResolver,
    ILogger<SignupCheckoutService> logger) : ISignupCheckoutService
{
    public async Task<Result<CheckoutRedirect>> CreateSessionAsync(
        CreateSignupCheckoutCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var intent = await handler.Execute<GetSignupIntent.Request, GetSignupIntent.Response?>(
                new GetSignupIntent.Request(command.SignupIntentId, command.Email),
                cancellationToken);

            var userId = intent?.UserId ?? Guid.Empty;
            if (userId == Guid.Empty)
            {
                return Result<CheckoutRedirect>.Failure(new ResultProblem(
                    "Account not found.",
                    "Create an account before starting checkout.",
                    StatusCodes.Status404NotFound));
            }

            var planPriceId = intent?.PlanPriceId ?? command.PlanPriceId;
            if (!planPriceId.HasValue || planPriceId.Value == Guid.Empty)
            {
                return Result<CheckoutRedirect>.Failure(new ResultProblem(
                    "Plan selection missing.",
                    "Select a plan before continuing to checkout.",
                    StatusCodes.Status400BadRequest));
            }

            var baseUrl = NormalizeBaseUrl(baseUrlResolver.ResolveBaseUrl());
            if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
            {
                return Result<CheckoutRedirect>.Failure(new ResultProblem(
                    "Invalid request.",
                    "Base URL is required to start checkout.",
                    StatusCodes.Status400BadRequest));
            }

            var planKey = intent?.PlanKey ?? command.PlanKey;
            var planInterval = intent?.PlanInterval ?? command.PlanInterval;
            var email = intent?.Email ?? command.Email;
            var intentId = intent?.IntentId ?? command.SignupIntentId;

            var (successUrl, cancelUrl) = BuildCheckoutUrls(
                baseUri.ToString().TrimEnd('/'),
                intentId,
                email,
                planKey,
                planInterval,
                command.ReturnUrl);

            var checkoutResult = await handler.Execute<
                CreateCheckoutSession.Request,
                Result<CreateCheckoutSession.Response>>(
                new CreateCheckoutSession.Request(
                    userId,
                    planPriceId.Value,
                    successUrl,
                    cancelUrl,
                    intentId,
                    email),
                cancellationToken);

            if (!checkoutResult.IsSuccess || checkoutResult.Value is null)
            {
                return Result<CheckoutRedirect>.Failure(checkoutResult.Problem!);
            }

            await TryRecordCheckoutAsync(intentId, email, checkoutResult.Value, cancellationToken);
            await TryUpdateAccountAccessAsync(userId, checkoutResult.Value, cancellationToken);

            return Result<CheckoutRedirect>.Success(new CheckoutRedirect(
                checkoutResult.Value.Url,
                checkoutResult.Value.SessionId));
        }
        catch (Exception exception)
        {
            return GatewayResultMapper.FromException<CheckoutRedirect>(exception, "Checkout failed.");
        }
    }

    public async Task<Result<CheckoutSessionDetails>> GetSessionAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await handler.Execute<
                GetCheckoutSession.Request,
                Result<GetCheckoutSession.Response>>(
                new GetCheckoutSession.Request(sessionId),
                cancellationToken);

            if (!result.IsSuccess || result.Value is null)
            {
                return Result<CheckoutSessionDetails>.Failure(result.Problem!);
            }

            var value = result.Value;
            var details = new CheckoutSessionDetails(
                value.SessionId,
                value.Status,
                value.PaymentStatus,
                value.Mode,
                value.CustomerId,
                value.SubscriptionId,
                value.PaymentIntentId,
                value.Currency,
                value.AmountTotal,
                value.Metadata);

            return Result<CheckoutSessionDetails>.Success(details);
        }
        catch (Exception exception)
        {
            return GatewayResultMapper.FromException<CheckoutSessionDetails>(exception, "Checkout lookup failed.");
        }
    }

    private async Task TryRecordCheckoutAsync(
        Guid? intentId,
        string? email,
        CreateCheckoutSession.Response checkout,
        CancellationToken cancellationToken)
    {
        try
        {
            await handler.Execute<SetSignupIntentCheckout.Request, SetSignupIntentCheckout.Response>(
                new SetSignupIntentCheckout.Request(
                    intentId,
                    email,
                    checkout.SessionId,
                    checkout.Url),
                cancellationToken);
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to record signup checkout session.");
            }
        }
    }

    private async Task TryUpdateAccountAccessAsync(
        Guid userId,
        CreateCheckoutSession.Response checkout,
        CancellationToken cancellationToken)
    {
        try
        {
            await handler.Execute<SetAccountAccess.Request, SetAccountAccess.Response>(
                new SetAccountAccess.Request(
                    userId,
                    AccountAccessStatus.Pending,
                    "checkout-required",
                    checkout.SessionId),
                cancellationToken);
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to update account access after checkout session creation.");
            }
        }
    }

    private static string NormalizeBaseUrl(string? baseUrl)
        => string.IsNullOrWhiteSpace(baseUrl) ? string.Empty : baseUrl.TrimEnd('/');

    private static (string SuccessUrl, string CancelUrl) BuildCheckoutUrls(
        string baseUrl,
        Guid? intentId,
        string? email,
        string? planKey,
        string? planInterval,
        string? returnUrl)
    {
        var successQuery = BuildQuery(
            ("intent", intentId?.ToString("D")),
            ("email", email),
            ("plan", planKey),
            ("interval", planInterval),
            ("returnUrl", returnUrl),
            ("session_id", "{CHECKOUT_SESSION_ID}"));

        var cancelQuery = BuildQuery(
            ("intent", intentId?.ToString("D")),
            ("email", email),
            ("plan", planKey),
            ("interval", planInterval),
            ("returnUrl", returnUrl));

        var successUrl = string.IsNullOrWhiteSpace(successQuery)
            ? $"{baseUrl}/Account/CheckoutComplete"
            : $"{baseUrl}/Account/CheckoutComplete?{successQuery}";

        var cancelUrl = string.IsNullOrWhiteSpace(cancelQuery)
            ? $"{baseUrl}/Account/Activate"
            : $"{baseUrl}/Account/Activate?{cancelQuery}";

        return (successUrl, cancelUrl);
    }

    private static string BuildQuery(params (string Key, string? Value)[] items)
    {
        var parts = new List<string>(items.Length);
        foreach (var (key, value) in items)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var encodedValue = key == "session_id" && value == "{CHECKOUT_SESSION_ID}"
                ? value
                : Uri.EscapeDataString(value);

            parts.Add($"{Uri.EscapeDataString(key)}={encodedValue}");
        }

        return string.Join("&", parts);
    }
}
