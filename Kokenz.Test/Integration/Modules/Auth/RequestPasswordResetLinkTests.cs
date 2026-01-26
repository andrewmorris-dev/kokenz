using System.Text.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Users;
using Kokenz.Web.Shared.Auth.Users.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Auth;

[Collection("Seeder")]
public sealed class RequestPasswordResetLinkTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly TestFixture _fixture;

    public RequestPasswordResetLinkTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RequestPasswordResetLinkEnqueuesOutboxEvent()
    {
        await EnsureConfirmedUserAsync();
        long? outboxMessageId = null;

        try
        {
            using var scope = _fixture.Services.CreateScope();
            var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
            using var contextScope = handlerAccessor.Set(new HandlerContext(
                UserId: null,
                RequestId: Guid.NewGuid().ToString("N"),
                CorrelationId: Guid.NewGuid().ToString("N"),
                IdempotencyKey: null));
            var handler = scope.ServiceProvider.GetRequiredService<HandlerInvoker>();

            await handler.Execute<RequestPasswordResetLink.Request, RequestPasswordResetLink.Response>(
                new RequestPasswordResetLink.Request("parent@kokenz.local", "https://app.kokenz.com"),
                CancellationToken.None);

            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var outbox = await FindOutboxEventAsync<PasswordResetLinkRequested>(
                db,
                evt => evt.UserId == TestAuthHandler.TestUserId && evt.Email == "parent@kokenz.local");

            outbox.Event.ShouldNotBeNull();
            outbox.Event!.ResetUrl.ShouldContain("https://app.kokenz.com/Account/ResetPassword");
            outbox.Event.ResetUrl.ShouldContain("code=");
            outbox.Event.RequestId.ShouldNotBe(Guid.Empty);
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(outboxMessageId);
        }
    }

    private async Task EnsureConfirmedUserAsync()
    {
        using var scope = _fixture.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var user = await userManager.FindByIdAsync(TestAuthHandler.TestUserId.ToString());
        if (user is null)
        {
            user = new AppUser
            {
                Id = TestAuthHandler.TestUserId,
                UserName = "parent@kokenz.local",
                Email = "parent@kokenz.local",
                DisplayName = "Parent",
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user);
            createResult.Succeeded.ShouldBeTrue(createResult.Errors.FirstOrDefault()?.Description);
            return;
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            var updateResult = await userManager.UpdateAsync(user);
            updateResult.Succeeded.ShouldBeTrue(updateResult.Errors.FirstOrDefault()?.Description);
        }
    }

    private static async Task<(long? MessageId, TEvent? Event)> FindOutboxEventAsync<TEvent>(
        AppDb db,
        Func<TEvent, bool> predicate)
    {
        var eventType = OutboxEventName.Resolve(typeof(TEvent));
        var outboxMessages = await db.OutboxMessages.AsNoTracking()
            .Where(message => message.MessageType == eventType)
            .OrderByDescending(message => message.Id)
            .ToListAsync();

        foreach (var message in outboxMessages)
        {
            var parsed = JsonSerializer.Deserialize<TEvent>(message.PayloadJson, JsonOptions);
            if (parsed is not null && predicate(parsed))
            {
                return (message.Id, parsed);
            }
        }

        return (null, default);
    }

    private async Task CleanupAsync(long? outboxMessageId)
    {
        if (!outboxMessageId.HasValue)
        {
            return;
        }

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var messages = await db.OutboxMessages
            .Where(message => message.Id == outboxMessageId.Value)
            .ToListAsync();
        db.OutboxMessages.RemoveRange(messages);

        await db.SaveChangesAsync();
    }
}
