using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Kokenz.Test.Unit.Modules.Auth.Policies;

public static class ProfileAuthorizationHandlerTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class HandleRequirementAsyncShould
    {
        [Fact]
        public async Task SucceedForAnyProfileWhenContextResolves()
        {
            var userId = Guid.NewGuid();
            var user = BuildUser(userId);
            var requirement = new ProfileRequirement(requiredType: null);
            var authContext = new AuthorizationHandlerContext([requirement], user, resource: null);

            var handler = new ProfileAuthorizationHandler(
                new FixedTokenResolver("token"),
                new FixedActiveProfileResolver(new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: false, RequiresPin: false, ParentVerifiedUntilUtc: null)));

            await handler.HandleAsync(authContext);

            authContext.HasSucceeded.ShouldBeTrue();
        }

        [Fact]
        public async Task FailWhenTokenMissing()
        {
            var userId = Guid.NewGuid();
            var user = BuildUser(userId);
            var requirement = new ProfileRequirement(requiredType: null);
            var authContext = new AuthorizationHandlerContext([requirement], user, resource: null);

            var handler = new ProfileAuthorizationHandler(
                new FixedTokenResolver(null),
                new FixedActiveProfileResolver(new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: true, RequiresPin: true, ParentVerifiedUntilUtc: DateTimeOffset.UtcNow.AddMinutes(5))));

            await handler.HandleAsync(authContext);

            authContext.HasSucceeded.ShouldBeFalse();
        }

        [Fact]
        public async Task EnforceParentVerificationForParentRequirement()
        {
            var userId = Guid.NewGuid();
            var user = BuildUser(userId);
            var requirement = new ProfileRequirement(requiredType: Kokenz.Web.Modules.Auth.Domain.Model.ProfileType.Parent);

            var now = DateTimeOffset.UtcNow;
            var cases = new[]
            {
                new { Context = new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: false, RequiresPin: false, ParentVerifiedUntilUtc: now.AddMinutes(5)), Expected = false },
                // When a parent profile does not require a PIN (no PIN set), verification window is not enforced.
                new { Context = new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: true, RequiresPin: false, ParentVerifiedUntilUtc: null), Expected = true },
                new { Context = new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: true, RequiresPin: true, ParentVerifiedUntilUtc: null), Expected = false },
                new { Context = new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: true, RequiresPin: true, ParentVerifiedUntilUtc: now.AddMinutes(-1)), Expected = false },
                new { Context = new ActiveProfileContext(Guid.NewGuid(), Guid.NewGuid(), IsParent: true, RequiresPin: true, ParentVerifiedUntilUtc: now.AddMinutes(5)), Expected = true }
            };

            foreach (var testCase in cases)
            {
                var authContext = new AuthorizationHandlerContext([requirement], user, resource: null);
                var handler = new ProfileAuthorizationHandler(
                    new FixedTokenResolver("token"),
                    new FixedActiveProfileResolver(testCase.Context));

                await handler.HandleAsync(authContext);

                authContext.HasSucceeded.ShouldBe(testCase.Expected);
            }
        }
    }

    private static ClaimsPrincipal BuildUser(Guid userId)
    {
        var identity = new ClaimsIdentity(
            [new Claim("sub", userId.ToString())],
            authenticationType: "test");
        return new ClaimsPrincipal(identity);
    }

    private sealed class FixedTokenResolver(string? token) : IDeviceSessionTokenResolver
    {
        public string? ResolveToken() => token;
    }

    private sealed class FixedActiveProfileResolver(ActiveProfileContext? context) : IActiveProfileContextResolver
    {
        public Task<ActiveProfileContext?> ResolveAsync(Guid userId, string deviceSessionToken, CancellationToken cancellationToken = default)
            => Task.FromResult(context);
    }
}
