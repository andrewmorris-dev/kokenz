using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Wallet.App.Problems;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using SharedAdjustChildTokens = Kokenz.Web.Shared.Wallet.Ledger.AdjustChildTokens;
using SharedApproveRedemption = Kokenz.Web.Shared.Wallet.Redemptions.ApproveRedemption;
using SharedGrantGoalRedemption = Kokenz.Web.Shared.Wallet.Redemptions.GrantGoalRedemption;

namespace Kokenz.Test.Integration.Modules.Wallet;

[Collection("Seeder")]
public sealed class RedemptionChargingPolicyTests
{
    private readonly TestFixture _fixture;

    public RedemptionChargingPolicyTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ApproveRedemption_DefaultsToFullCost_AndFailsIfInsufficient()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var adjustHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
        await adjustHandler.Execute(
            new SharedAdjustChildTokens.Request(childProfileId, Amount: 5, Reason: "seed"),
            CancellationToken.None);

        var redemption = WalletRedemption.CreatePending(
            householdId,
            childProfileId,
            requestedByProfileId: childProfileId,
            goalId,
            goalName,
            goalTokenCost,
            redemptionRequiresApproval: true);
        db.WalletRedemptions.Add(redemption);

        await db.SaveChangesAsync();

        var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedApproveRedemption.Request, SharedApproveRedemption.Response>>();

        var ex = await Should.ThrowAsync<InsufficientTokenBalanceException>(() =>
            handler.Execute(
                new Kokenz.Web.Shared.Wallet.Redemptions.ApproveRedemption.Request(redemption.Id),
                CancellationToken.None));

        ex.HouseholdId.ShouldBe(householdId);
        ex.ChildProfileId.ShouldBe(childProfileId);
        ex.CurrentBalance.ShouldBe(5);
        ex.RequestedDelta.ShouldBe(-goalTokenCost);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ApproveRedemption_AllowsExplicitDiscount_WithReason()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var adjustHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
        await adjustHandler.Execute(
            new SharedAdjustChildTokens.Request(childProfileId, Amount: 5, Reason: "seed"),
            CancellationToken.None);

        var redemption = WalletRedemption.CreatePending(
            householdId,
            childProfileId,
            requestedByProfileId: childProfileId,
            goalId,
            goalName,
            goalTokenCost,
            redemptionRequiresApproval: true);
        db.WalletRedemptions.Add(redemption);

        await db.SaveChangesAsync();

        var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedApproveRedemption.Request, SharedApproveRedemption.Response>>();

        var response = await handler.Execute(
            new Kokenz.Web.Shared.Wallet.Redemptions.ApproveRedemption.Request(
                redemption.Id,
                TokensToCharge: 5,
                OverrideReason: "Good behavior bonus"),
            CancellationToken.None);

        response.Redemption.Status.ShouldBe("approved");
        response.Redemption.TokensCharged.ShouldBe(5);
        response.Redemption.Balance.ShouldBe(0);

        var storedAccount = await db.WalletAccounts.AsNoTracking()
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        storedAccount.Balance.ShouldBe(0);

        var entry = await db.WalletLedgerEntries.AsNoTracking()
            .SingleAsync(x => x.ReferenceType == WalletLedgerReferenceTypes.Redemption && x.ReferenceId == redemption.Id);
        entry.EntryType.ShouldBe(WalletLedgerEntryTypes.Spent);
        entry.Amount.ShouldBe(-5);
        entry.BalanceAfter.ShouldBe(0);
        entry.ActorProfileId.ShouldBe(parentProfileId);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ApproveRedemption_RequiresReason_WhenDiscounting()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var adjustHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
        await adjustHandler.Execute(
            new SharedAdjustChildTokens.Request(childProfileId, Amount: 5, Reason: "seed"),
            CancellationToken.None);

        var redemption = WalletRedemption.CreatePending(
            householdId,
            childProfileId,
            requestedByProfileId: childProfileId,
            goalId,
            goalName,
            goalTokenCost,
            redemptionRequiresApproval: true);
        db.WalletRedemptions.Add(redemption);

        await db.SaveChangesAsync();

        var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedApproveRedemption.Request, SharedApproveRedemption.Response>>();

        var ex = await Should.ThrowAsync<ApiProblemException>(() =>
            handler.Execute(
                new Kokenz.Web.Shared.Wallet.Redemptions.ApproveRedemption.Request(
                    redemption.Id,
                    TokensToCharge: 5,
                    OverrideReason: null),
                CancellationToken.None));

        ex.Code.ShouldBe("override_reason_required");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GrantGoalRedemption_DefaultsToFullCost_AndFailsIfInsufficient()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var adjustHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
        await adjustHandler.Execute(
            new SharedAdjustChildTokens.Request(childProfileId, Amount: 5, Reason: "seed"),
            CancellationToken.None);

        var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedGrantGoalRedemption.Request, SharedGrantGoalRedemption.Response>>();

        var ex = await Should.ThrowAsync<InsufficientTokenBalanceException>(() =>
            handler.Execute(
                new SharedGrantGoalRedemption.Request(
                    childProfileId,
                    goalId,
                    goalName,
                    goalTokenCost,
                    RedemptionRequiresApproval: true),
                CancellationToken.None));

        ex.HouseholdId.ShouldBe(householdId);
        ex.ChildProfileId.ShouldBe(childProfileId);
        ex.CurrentBalance.ShouldBe(5);
        ex.RequestedDelta.ShouldBe(-goalTokenCost);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GrantGoalRedemption_AllowsExplicitDiscount_WithReason()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var adjustHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
        await adjustHandler.Execute(
            new SharedAdjustChildTokens.Request(childProfileId, Amount: 5, Reason: "seed"),
            CancellationToken.None);

        var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedGrantGoalRedemption.Request, SharedGrantGoalRedemption.Response>>();

        var response = await handler.Execute(
            new SharedGrantGoalRedemption.Request(
                childProfileId,
                goalId,
                goalName,
                goalTokenCost,
                RedemptionRequiresApproval: true,
                TokensToCharge: 5,
                OverrideReason: "Good behavior bonus"),
            CancellationToken.None);

        response.Redemption.Status.ShouldBe("approved");
        response.Redemption.TokensCharged.ShouldBe(5);
        response.Redemption.Balance.ShouldBe(0);

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var storedAccount = await db.WalletAccounts.AsNoTracking()
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        storedAccount.Balance.ShouldBe(0);

        var redemption = await db.WalletRedemptions.AsNoTracking()
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        redemption.Status.ShouldBe(WalletRedemptionStatus.Approved);

        var entry = await db.WalletLedgerEntries.AsNoTracking()
            .SingleAsync(x => x.ReferenceType == WalletLedgerReferenceTypes.Redemption && x.ReferenceId == redemption.Id);
        entry.EntryType.ShouldBe(WalletLedgerEntryTypes.Spent);
        entry.Amount.ShouldBe(-5);
        entry.BalanceAfter.ShouldBe(0);
        entry.ActorProfileId.ShouldBe(parentProfileId);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GrantGoalRedemption_RequiresReason_WhenDiscounting()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var adjustHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
        await adjustHandler.Execute(
            new SharedAdjustChildTokens.Request(childProfileId, Amount: 5, Reason: "seed"),
            CancellationToken.None);

        var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedGrantGoalRedemption.Request, SharedGrantGoalRedemption.Response>>();

        var ex = await Should.ThrowAsync<ApiProblemException>(() =>
            handler.Execute(
                new SharedGrantGoalRedemption.Request(
                    childProfileId,
                    goalId,
                    goalName,
                    goalTokenCost,
                    RedemptionRequiresApproval: true,
                    TokensToCharge: 5,
                    OverrideReason: null),
                CancellationToken.None));

        ex.Code.ShouldBe("override_reason_required");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ApproveRedemption_ConcurrentApprovals_DebitsOnlyOnce()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        var goalId = Guid.CreateVersion7();
        const string goalName = "Ice Cream";
        const int goalTokenCost = 10;

        Guid redemptionId;
        using (var setupScope = _fixture.Services.CreateScope())
        {
            var handlerAccessor = setupScope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
            using var contextScope = handlerAccessor.Set(new HandlerContext(
                UserId: null,
                RequestId: Guid.NewGuid().ToString("N"),
                CorrelationId: Guid.NewGuid().ToString("N"),
                IdempotencyKey: null,
                HouseholdId: householdId,
                ProfileId: parentProfileId));

            var adjustHandler = setupScope.ServiceProvider.GetRequiredService<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>();
            await adjustHandler.Execute(
                new SharedAdjustChildTokens.Request(childProfileId, Amount: goalTokenCost, Reason: "seed"),
                CancellationToken.None);

            var db = setupScope.ServiceProvider.GetRequiredService<AppDb>();
            var redemption = WalletRedemption.CreatePending(
                householdId,
                childProfileId,
                requestedByProfileId: childProfileId,
                goalId,
                goalName,
                goalTokenCost,
                redemptionRequiresApproval: true);

            db.WalletRedemptions.Add(redemption);
            await db.SaveChangesAsync();
            redemptionId = redemption.Id;
        }

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<Exception?> ApproveAttempt()
        {
            using var scope = _fixture.Services.CreateScope();
            var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
            using var contextScope = handlerAccessor.Set(new HandlerContext(
                UserId: null,
                RequestId: Guid.NewGuid().ToString("N"),
                CorrelationId: Guid.NewGuid().ToString("N"),
                IdempotencyKey: null,
                HouseholdId: householdId,
                ProfileId: parentProfileId));

            var handler = scope.ServiceProvider.GetRequiredService<IHandler<SharedApproveRedemption.Request, SharedApproveRedemption.Response>>();

            await gate.Task;
            try
            {
                await handler.Execute(
                    new SharedApproveRedemption.Request(redemptionId),
                    CancellationToken.None);
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var attemptA = ApproveAttempt();
        var attemptB = ApproveAttempt();
        gate.SetResult();

        var outcomes = await Task.WhenAll(attemptA, attemptB);

        outcomes.Count(x => x is null).ShouldBe(1);
        outcomes.Count(x => x is not null).ShouldBe(1);

        var failure = outcomes.Single(x => x is not null)!;
        (failure is ApiProblemException || failure is ConcurrencyException || failure is DbUpdateException)
            .ShouldBeTrue();

        using var assertionScope = _fixture.Services.CreateScope();
        var assertionDb = assertionScope.ServiceProvider.GetRequiredService<AppDb>();

        var account = await assertionDb.WalletAccounts.AsNoTracking()
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        account.Balance.ShouldBe(0);

        var redemptionRecord = await assertionDb.WalletRedemptions.AsNoTracking()
            .SingleAsync(x => x.Id == redemptionId);
        redemptionRecord.Status.ShouldBe(WalletRedemptionStatus.Approved);
        redemptionRecord.TokensCharged.ShouldBe(goalTokenCost);

        var ledgerEntries = await assertionDb.WalletLedgerEntries.AsNoTracking()
            .Where(x => x.ReferenceType == WalletLedgerReferenceTypes.Redemption && x.ReferenceId == redemptionId)
            .ToListAsync();
        ledgerEntries.Count.ShouldBe(1);
    }
}
