using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using SharedAdjustChildTokens = Kokenz.Web.Shared.Wallet.Ledger.AdjustChildTokens;
using SharedReconcileChildBalance = Kokenz.Web.Shared.Wallet.Ledger.ReconcileChildBalance;

namespace Kokenz.Test.Integration.Modules.Wallet;

[Collection("Seeder")]
public sealed class ReconcileChildBalanceTests
{
    private readonly TestFixture _fixture;

    public ReconcileChildBalanceTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileChildBalance_RepairsCachedBalance_FromLedger()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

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

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var account = await db.WalletAccounts
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);

        // Simulate drift: mutate the cached balance without writing a ledger entry.
        account.ApplyDelta(2);
        await db.SaveChangesAsync();

        var reconcileHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>>();
        var response = await reconcileHandler.Execute(
            new SharedReconcileChildBalance.Request(childProfileId, VerifyLedger: true),
            CancellationToken.None);

        response.ChildProfileId.ShouldBe(childProfileId);
        response.CachedBalanceBefore.ShouldBe(7);
        response.LedgerBalance.ShouldBe(5);
        response.CachedBalanceAfter.ShouldBe(5);
        response.WasRepaired.ShouldBeTrue();
        response.VerifiedLedger.ShouldBeTrue();

        var stored = await db.WalletAccounts.AsNoTracking()
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        stored.Balance.ShouldBe(5);

        // Reconciliation should not create new ledger entries.
        var ledgerCount = await db.WalletLedgerEntries.AsNoTracking()
            .CountAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        ledgerCount.ShouldBe(1);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileChildBalance_DoesNotCreateAccount_WhenNoLedgerEntriesExist()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

        using var scope = _fixture.Services.CreateScope();
        var handlerAccessor = scope.ServiceProvider.GetRequiredService<IHandlerContextAccessor>();
        using var contextScope = handlerAccessor.Set(new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: null,
            HouseholdId: householdId,
            ProfileId: parentProfileId));

        var reconcileHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>>();
        var response = await reconcileHandler.Execute(
            new SharedReconcileChildBalance.Request(childProfileId, VerifyLedger: true),
            CancellationToken.None);

        response.ChildProfileId.ShouldBe(childProfileId);
        response.CachedBalanceBefore.ShouldBe(0);
        response.LedgerBalance.ShouldBe(0);
        response.CachedBalanceAfter.ShouldBe(0);
        response.WasRepaired.ShouldBeFalse();

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var exists = await db.WalletAccounts.AsNoTracking()
            .AnyAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);
        exists.ShouldBeFalse();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileChildBalance_VerifiesUsingAppendOrder_WhenOccurredOnUtcIsBackdated()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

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

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var account = await db.WalletAccounts
            .SingleAsync(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId);

        account.ApplyDelta(2);

        // Append a new entry with an older event time.
        // Verification must use append order, not OccurredOnUtc ordering.
        var backdatedEntry = WalletLedgerEntry.Create(
            householdId,
            childProfileId,
            actorProfileId: parentProfileId,
            WalletLedgerEntryTypes.Adjustment,
            amount: 2,
            reason: "manual backdated event",
            occurredOnUtc: DateTimeOffset.UtcNow.AddDays(-7),
            balanceAfter: 7);

        db.WalletLedgerEntries.Add(backdatedEntry);
        await db.SaveChangesAsync();

        var reconcileHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>>();
        var response = await reconcileHandler.Execute(
            new SharedReconcileChildBalance.Request(childProfileId, VerifyLedger: true),
            CancellationToken.None);

        response.ChildProfileId.ShouldBe(childProfileId);
        response.CachedBalanceBefore.ShouldBe(7);
        response.LedgerBalance.ShouldBe(7);
        response.CachedBalanceAfter.ShouldBe(7);
        response.WasRepaired.ShouldBeFalse();
        response.VerifiedLedger.ShouldBeTrue();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileChildBalance_ThrowsLedgerInconsistent_WhenRunningSumDoesNotMatchBalanceAfter()
    {
        var householdId = Guid.CreateVersion7();
        var parentProfileId = Guid.CreateVersion7();
        var childProfileId = Guid.CreateVersion7();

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

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var inconsistentEntry = WalletLedgerEntry.Create(
            householdId,
            childProfileId,
            actorProfileId: parentProfileId,
            WalletLedgerEntryTypes.Adjustment,
            amount: 1,
            reason: "seed inconsistent",
            occurredOnUtc: DateTimeOffset.UtcNow.AddSeconds(1),
            balanceAfter: 5); // should be 6
        db.WalletLedgerEntries.Add(inconsistentEntry);
        await db.SaveChangesAsync();

        var reconcileHandler = scope.ServiceProvider.GetRequiredService<IHandler<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>>();
        var ex = await Should.ThrowAsync<ApiProblemException>(() =>
            reconcileHandler.Execute(
                new SharedReconcileChildBalance.Request(childProfileId, VerifyLedger: true),
                CancellationToken.None));

        ex.Code.ShouldBe("ledger_inconsistent");
        ex.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}
