using System.Security.Claims;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Test.Unit.Platform.Core.Handler.Decorators;

public static class HandlerContextDecoratorTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class InvokeShould
    {
        [Fact]
        public async Task ReuseParentContextAndCreateNewRequestId()
        {
            var accessor = new HandlerContextAccessor();
            var parent = new HandlerContext("user-1", "request-1", "corr-1", "idem-1");

            using var parentScope = accessor.Set(parent);
            var decorator = new HandlerContextDecorator(accessor, null, new NullDeviceSessionTokenResolver());

            HandlerContext? observed = null;

            var result = await decorator.Invoke<HandlerContext, string>((_, _) =>
            {
                observed = accessor.Current;
                return Task.FromResult("ok");
            }, parent, CancellationToken.None);

            result.ShouldBe("ok");
            observed.ShouldNotBeNull();
            observed!.CorrelationId.ShouldBe(parent.CorrelationId);
            observed.RequestId.ShouldNotBe(parent.RequestId);
            observed.UserId.ShouldBe(parent.UserId);
            accessor.Current.ShouldBe(parent);
        }

        [Fact]
        public async Task BuildContextFromHttpRequest()
        {
            var accessor = new HandlerContextAccessor();
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["X-Correlation-Id"] = "corr-42";
            httpContext.Request.Headers["X-Request-Id"] = "req-42";
            httpContext.Request.Headers["Idempotency-Key"] = "idem-42";
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("sub", "user-42")],
                "test"));

            var httpAccessor = new HttpContextAccessor { HttpContext = httpContext };
            var decorator = new HandlerContextDecorator(accessor, httpAccessor, new NullDeviceSessionTokenResolver());

            HandlerContext? observed = null;
            var storedDuringCall = false;

            await decorator.Invoke<string, string>((_, _) =>
            {
                observed = accessor.Current;
                storedDuringCall = httpContext.Items.ContainsKey(HandlerContextItems.HttpContextKey);
                return Task.FromResult("ok");
            }, "request", CancellationToken.None);

            observed.ShouldNotBeNull();
            observed!.UserId.ShouldBe("user-42");
            observed.CorrelationId.ShouldBe("corr-42");
            observed.RequestId.ShouldBe("req-42");
            observed.IdempotencyKey.ShouldBe("idem-42");
            storedDuringCall.ShouldBeTrue();
            httpContext.Items.ContainsKey(HandlerContextItems.HttpContextKey).ShouldBeFalse();
            accessor.Current.ShouldBeNull();
        }

        [Fact]
        public async Task EnrichContextWithActiveProfileFromHttpRequest()
        {
            var accessor = new HandlerContextAccessor();
            var userId = Guid.NewGuid();
            var householdId = Guid.NewGuid();
            var profileId = Guid.NewGuid();

            var httpContext = new DefaultHttpContext();
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("sub", userId.ToString())],
                "test"));

            var httpAccessor = new HttpContextAccessor { HttpContext = httpContext };
            var tokenResolver = new FixedTokenResolver("device-session-token");
            var activeProfileResolver = new FixedActiveProfileResolver(
                new ActiveProfileContext(householdId, profileId, IsParent: true, RequiresPin: false, ParentVerifiedUntilUtc: null));

            var decorator = new HandlerContextDecorator(
                accessor,
                httpAccessor,
                tokenResolver,
                activeProfileResolver);

            HandlerContext? observed = null;

            await decorator.Invoke<string, string>((_, _) =>
            {
                observed = accessor.Current;
                return Task.FromResult("ok");
            }, "request", CancellationToken.None);

            observed.ShouldNotBeNull();
            observed!.UserId.ShouldBe(userId.ToString());
            observed.HouseholdId.ShouldBe(householdId);
            observed.ProfileId.ShouldBe(profileId);
        }

        [Fact]
        public async Task BuildContextFromAuthenticationState()
        {
            var accessor = new HandlerContextAccessor();
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "user-99")],
                "test"));

            var authProvider = new TestAuthStateProvider(user);
            var decorator = new HandlerContextDecorator(accessor, null, new NullDeviceSessionTokenResolver(), auth: authProvider);

            HandlerContext? observed = null;

            await decorator.Invoke<int, int>((_, _) =>
            {
                observed = accessor.Current;
                return Task.FromResult(7);
            }, 7, CancellationToken.None);

            observed.ShouldNotBeNull();
            observed!.UserId.ShouldBe("user-99");
            observed.RequestId.ShouldNotBeNull();
            observed.CorrelationId.ShouldNotBeNull();
            observed.IdempotencyKey.ShouldBeNull();
            accessor.Current.ShouldBeNull();
        }

        [Fact]
        public async Task BuildBackgroundContextWhenNoOtherInputs()
        {
            var accessor = new HandlerContextAccessor();
            var decorator = new HandlerContextDecorator(accessor, null, new NullDeviceSessionTokenResolver());

            HandlerContext? observed = null;

            await decorator.Invoke<string, string>((_, _) =>
            {
                observed = accessor.Current;
                return Task.FromResult("ok");
            }, "request", CancellationToken.None);

            observed.ShouldNotBeNull();
            observed!.UserId.ShouldBeNull();
            observed.RequestId.ShouldNotBeNull();
            observed.CorrelationId.ShouldNotBeNull();
            observed.IdempotencyKey.ShouldBeNull();
            accessor.Current.ShouldBeNull();
        }
    }

    private sealed class TestAuthStateProvider(ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(user));
    }

    private sealed class NullDeviceSessionTokenResolver : IDeviceSessionTokenResolver
    {
        public string? ResolveToken() => null;
    }

    private sealed class FixedTokenResolver(string token) : IDeviceSessionTokenResolver
    {
        public string? ResolveToken() => token;
    }

    private sealed class FixedActiveProfileResolver(ActiveProfileContext? context) : IActiveProfileContextResolver
    {
        public Task<ActiveProfileContext?> ResolveAsync(Guid userId, string deviceSessionToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(context);
    }
}
