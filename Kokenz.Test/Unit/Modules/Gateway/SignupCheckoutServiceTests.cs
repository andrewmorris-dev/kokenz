using Kokenz.Shared.Results;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Modules.Gateway.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Kokenz.Web.Platform.Core.Services;
using Kokenz.Web.Shared.Auth.Signup;
using Kokenz.Web.Shared.Billing.Checkout;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kokenz.Test.Unit.Modules.Gateway;

public sealed class SignupCheckoutServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task CreateSessionUsesSignupIntentAndRecordsCheckout()
    {
        var intentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var planPriceId = Guid.NewGuid();
        var sessionId = "cs_test_123";
        var checkoutUrl = "https://checkout.stripe.test/session";
        var email = "parent@example.com";
        var planKey = "family";
        var planInterval = "monthly";

        var getIntentHandler = new GetSignupIntentHandler(new GetSignupIntent.Response(
            intentId,
            userId,
            email,
            planKey,
            planInterval,
            planPriceId,
            "pending"));
        var createCheckoutHandler = new CreateCheckoutSessionHandler(new CreateCheckoutSession.Response(
            checkoutUrl,
            sessionId,
            "cus_test"));
        var setIntentCheckoutHandler = new SetSignupIntentCheckoutHandler();
        var setAccountAccessHandler = new SetAccountAccessHandler();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<GetSignupIntent.Request, GetSignupIntent.Response?>>(getIntentHandler);
        services.AddSingleton<IHandler<CreateCheckoutSession.Request, CreateCheckoutSession.Response>>(createCheckoutHandler);
        services.AddSingleton<IHandler<SetSignupIntentCheckout.Request, SetSignupIntentCheckout.Response>>(setIntentCheckoutHandler);
        services.AddSingleton<IHandler<SetAccountAccess.Request, SetAccountAccess.Response>>(setAccountAccessHandler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new SignupCheckoutService(
            invoker,
            new FixedBaseUrlResolver("https://app.kokenz.com"),
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<SignupCheckoutService>.Instance);

        var command = new CreateSignupCheckoutCommand(
            intentId,
            "fallback@example.com",
            "fallback",
            "yearly",
            null,
            "/welcome");

        var result = await service.CreateSessionAsync(command);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Url.ShouldBe(checkoutUrl);
        result.Value.SessionId.ShouldBe(sessionId);

        createCheckoutHandler.LastRequest.ShouldNotBeNull();
        createCheckoutHandler.LastRequest!.UserId.ShouldBe(userId);
        createCheckoutHandler.LastRequest.PlanPriceId.ShouldBe(planPriceId);
        createCheckoutHandler.LastRequest.SignupIntentId.ShouldBe(intentId);
        createCheckoutHandler.LastRequest.CustomerEmail.ShouldBe(email);
        createCheckoutHandler.LastRequest.SuccessUrl.ShouldBe(
            $"https://app.kokenz.com/Account/CheckoutComplete?intent={intentId:D}&email=parent%40example.com&plan={planKey}&interval={planInterval}&returnUrl=%2Fwelcome&session_id={{CHECKOUT_SESSION_ID}}");
        createCheckoutHandler.LastRequest.CancelUrl.ShouldBe(
            $"https://app.kokenz.com/Account/Activate?intent={intentId:D}&email=parent%40example.com&plan={planKey}&interval={planInterval}&returnUrl=%2Fwelcome");

        setIntentCheckoutHandler.LastRequest.ShouldNotBeNull();
        setIntentCheckoutHandler.LastRequest!.IntentId.ShouldBe(intentId);
        setIntentCheckoutHandler.LastRequest.Email.ShouldBe(email);
        setIntentCheckoutHandler.LastRequest.CheckoutSessionId.ShouldBe(sessionId);
        setIntentCheckoutHandler.LastRequest.CheckoutUrl.ShouldBe(checkoutUrl);

        setAccountAccessHandler.LastRequest.ShouldNotBeNull();
        setAccountAccessHandler.LastRequest!.UserId.ShouldBe(userId);
        setAccountAccessHandler.LastRequest.Status.ShouldBe(AccountAccessStatus.Pending);
        setAccountAccessHandler.LastRequest.Reason.ShouldBe("checkout-required");
        setAccountAccessHandler.LastRequest.CheckoutSessionId.ShouldBe(sessionId);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task CreateSessionFailsWhenBaseUrlMissing()
    {
        var intentId = Guid.NewGuid();
        var getIntentHandler = new GetSignupIntentHandler(new GetSignupIntent.Response(
            intentId,
            Guid.NewGuid(),
            "parent@example.com",
            "family",
            "monthly",
            Guid.NewGuid(),
            "pending"));

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<GetSignupIntent.Request, GetSignupIntent.Response?>>(getIntentHandler);
        services.AddSingleton<IHandler<CreateCheckoutSession.Request, CreateCheckoutSession.Response>>(
            new CreateCheckoutSessionHandler(new CreateCheckoutSession.Response("https://checkout", "cs_test", "cus_test")));
        services.AddSingleton<IHandler<SetSignupIntentCheckout.Request, SetSignupIntentCheckout.Response>>(
            new SetSignupIntentCheckoutHandler());
        services.AddSingleton<IHandler<SetAccountAccess.Request, SetAccountAccess.Response>>(
            new SetAccountAccessHandler());
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new SignupCheckoutService(
            invoker,
            new FixedBaseUrlResolver(null),
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<SignupCheckoutService>.Instance);

        var command = new CreateSignupCheckoutCommand(
            intentId,
            "parent@example.com",
            "family",
            "monthly",
            null,
            null);

        var result = await service.CreateSessionAsync(command);

        result.IsSuccess.ShouldBeFalse();
        result.Problem.ShouldNotBeNull();
        result.Problem!.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task CreateSessionFailsWhenUserMissing()
    {
        var intentId = Guid.NewGuid();
        var getIntentHandler = new GetSignupIntentHandler(new GetSignupIntent.Response(
            intentId,
            null,
            "parent@example.com",
            "family",
            "monthly",
            Guid.NewGuid(),
            "pending"));

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<GetSignupIntent.Request, GetSignupIntent.Response?>>(getIntentHandler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new SignupCheckoutService(
            invoker,
            new FixedBaseUrlResolver("https://app.kokenz.com"),
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<SignupCheckoutService>.Instance);

        var command = new CreateSignupCheckoutCommand(
            intentId,
            "parent@example.com",
            "family",
            "monthly",
            null,
            null);

        var result = await service.CreateSessionAsync(command);

        result.IsSuccess.ShouldBeFalse();
        result.Problem.ShouldNotBeNull();
        result.Problem!.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task GetSessionMapsCheckoutDetails()
    {
        var response = new GetCheckoutSession.Response(
            "cs_123",
            "complete",
            "paid",
            "subscription",
            "cus_123",
            "sub_123",
            "pi_123",
            "usd",
            1299,
            new Dictionary<string, string> { ["plan"] = "family" });

        var getSessionHandler = new GetCheckoutSessionHandler(response);

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<GetCheckoutSession.Request, GetCheckoutSession.Response>>(getSessionHandler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new SignupCheckoutService(
            invoker,
            new FixedBaseUrlResolver("https://app.kokenz.com"),
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<SignupCheckoutService>.Instance);

        var result = await service.GetSessionAsync("cs_123");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.SessionId.ShouldBe(response.SessionId);
        result.Value.Status.ShouldBe(response.Status);
        result.Value.PaymentStatus.ShouldBe(response.PaymentStatus);
        result.Value.Mode.ShouldBe(response.Mode);
        result.Value.CustomerId.ShouldBe(response.CustomerId);
        result.Value.SubscriptionId.ShouldBe(response.SubscriptionId);
        result.Value.PaymentIntentId.ShouldBe(response.PaymentIntentId);
        result.Value.Currency.ShouldBe(response.Currency);
        result.Value.AmountTotal.ShouldBe(response.AmountTotal);
        result.Value.Metadata.ShouldBe(response.Metadata);
    }

    private sealed class GetSignupIntentHandler(GetSignupIntent.Response? response)
        : IHandler<GetSignupIntent.Request, GetSignupIntent.Response?>
    {
        public GetSignupIntent.Request? LastRequest { get; private set; }
        public Task<GetSignupIntent.Response?> Execute(GetSignupIntent.Request request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(response);
        }
    }

    private sealed class CreateCheckoutSessionHandler(CreateCheckoutSession.Response response)
        : IHandler<CreateCheckoutSession.Request, CreateCheckoutSession.Response>
    {
        public CreateCheckoutSession.Request? LastRequest { get; private set; }
        public Task<CreateCheckoutSession.Response> Execute(
            CreateCheckoutSession.Request request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(response);
        }
    }

    private sealed class SetSignupIntentCheckoutHandler : IHandler<SetSignupIntentCheckout.Request, SetSignupIntentCheckout.Response>
    {
        public SetSignupIntentCheckout.Request? LastRequest { get; private set; }
        public Task<SetSignupIntentCheckout.Response> Execute(
            SetSignupIntentCheckout.Request request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new SetSignupIntentCheckout.Response(request.IntentId, true));
        }
    }

    private sealed class SetAccountAccessHandler : IHandler<SetAccountAccess.Request, SetAccountAccess.Response>
    {
        public SetAccountAccess.Request? LastRequest { get; private set; }
        public Task<SetAccountAccess.Response> Execute(
            SetAccountAccess.Request request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new SetAccountAccess.Response(Guid.NewGuid(), request.Status));
        }
    }

    private sealed class GetCheckoutSessionHandler(GetCheckoutSession.Response response)
        : IHandler<GetCheckoutSession.Request, GetCheckoutSession.Response>
    {
        public Task<GetCheckoutSession.Response> Execute(
            GetCheckoutSession.Request request,
            CancellationToken cancellationToken) => Task.FromResult(response);
    }

    private sealed class FixedBaseUrlResolver(string? baseUrl) : IBaseUrlResolver
    {
        public string? ResolveBaseUrl() => baseUrl;
    }
}
