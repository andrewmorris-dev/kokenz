using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Modules.Gateway.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Kokenz.Web.Shared.Wallet.Ledger;
using Microsoft.Extensions.DependencyInjection;
using SharedAdjustChildTokens = Kokenz.Web.Shared.Wallet.Ledger.AdjustChildTokens;
using SharedGetChildWalletLedger = Kokenz.Web.Shared.Wallet.Ledger.GetChildWalletLedger;
using SharedReconcileChildBalance = Kokenz.Web.Shared.Wallet.Ledger.ReconcileChildBalance;

namespace Kokenz.Test.Unit.Modules.Gateway;

public sealed class WalletServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task GetChildLedgerMapsEntries()
    {
        var childProfileId = Guid.CreateVersion7();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<SharedGetChildWalletLedger.Request, SharedGetChildWalletLedger.Response>>(
            _ => new GetChildLedgerHandler(childProfileId));

        var provider = services.BuildServiceProvider();
        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var walletService = new WalletService(invoker, Array.Empty<IExceptionProblemMapper>());

        var result = await walletService.GetChildLedger(childProfileId, take: 25, cancellationToken: CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();

        result.Value!.ChildProfileId.ShouldBe(childProfileId);
        result.Value.Balance.ShouldBe(12);
        result.Value.Entries.Count.ShouldBe(1);
        result.Value.Entries[0].EntryType.ShouldBe("adjustment");
        result.Value.Entries[0].Amount.ShouldBe(12);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task AdjustChildTokensMapsResponse()
    {
        var childProfileId = Guid.CreateVersion7();
        var ledgerEntryId = Guid.CreateVersion7();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>>(
            _ => new AdjustTokensHandler(ledgerEntryId, balance: 7));

        var provider = services.BuildServiceProvider();
        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var walletService = new WalletService(invoker, Array.Empty<IExceptionProblemMapper>());

        var result = await walletService.AdjustChildTokens(childProfileId, amount: 7, reason: "bonus", cancellationToken: CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.LedgerEntryId.ShouldBe(ledgerEntryId);
        result.Value.Balance.ShouldBe(7);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ReconcileChildBalanceMapsResponse()
    {
        var childProfileId = Guid.CreateVersion7();
        var latestLedgerEntryId = Guid.CreateVersion7();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>>(
            _ => new ReconcileHandler(childProfileId, latestLedgerEntryId));

        var provider = services.BuildServiceProvider();
        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var walletService = new WalletService(invoker, Array.Empty<IExceptionProblemMapper>());

        var result = await walletService.ReconcileChildBalance(childProfileId, verifyLedger: true, cancellationToken: CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.ChildProfileId.ShouldBe(childProfileId);
        result.Value.CachedBalanceBefore.ShouldBe(12);
        result.Value.LedgerBalance.ShouldBe(10);
        result.Value.CachedBalanceAfter.ShouldBe(10);
        result.Value.WasRepaired.ShouldBeTrue();
        result.Value.LatestLedgerEntryId.ShouldBe(latestLedgerEntryId);
        result.Value.LedgerEntryCount.ShouldBe(99);
        result.Value.VerifiedLedger.ShouldBeTrue();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task GetChildLedgerReturnsMappedProblemWhenHandlerThrows()
    {
        var childProfileId = Guid.CreateVersion7();

        var services = new ServiceCollection();
        services.AddSingleton(typeof(IHandler<,>), typeof(ThrowingHandler<,>));

        var provider = services.BuildServiceProvider();
        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var walletService = new WalletService(invoker, new[] { new TestProblemMapper() });

        var result = await walletService.GetChildLedger(childProfileId, cancellationToken: CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Problem.ShouldNotBeNull();
        result.Problem!.Code.ShouldBe("mapped_error");
        result.StatusCode.ShouldBe(418);
    }

    private sealed class GetChildLedgerHandler(Guid childProfileId)
        : IHandler<SharedGetChildWalletLedger.Request, SharedGetChildWalletLedger.Response>
    {
        public Task<SharedGetChildWalletLedger.Response> Execute(
            SharedGetChildWalletLedger.Request request,
            CancellationToken cancellationToken)
        {
            request.ChildProfileId.ShouldBe(childProfileId);
            request.Take.ShouldBe(25);

            var ledger = new WalletLedgerResponse(
                childProfileId,
                Balance: 12,
                Entries: new[]
                {
                    new WalletLedgerEntryItem(
                        Guid.CreateVersion7(),
                        "adjustment",
                        Amount: 12,
                        BalanceAfter: 12,
                        Reason: "bonus",
                        ActorProfileId: Guid.CreateVersion7(),
                        OccurredOnUtc: DateTimeOffset.UtcNow,
                        ReferenceType: null,
                        ReferenceId: null)
                });

            return Task.FromResult(new SharedGetChildWalletLedger.Response(ledger));
        }
    }

    private sealed class AdjustTokensHandler(Guid ledgerEntryId, int balance)
        : IHandler<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>
    {
        public Task<SharedAdjustChildTokens.Response> Execute(SharedAdjustChildTokens.Request request, CancellationToken cancellationToken)
            => Task.FromResult(new SharedAdjustChildTokens.Response(ledgerEntryId, balance));
    }

    private sealed class ReconcileHandler(Guid expectedChildProfileId, Guid latestLedgerEntryId)
        : IHandler<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>
    {
        public Task<SharedReconcileChildBalance.Response> Execute(SharedReconcileChildBalance.Request request, CancellationToken cancellationToken)
        {
            request.ChildProfileId.ShouldBe(expectedChildProfileId);
            request.VerifyLedger.ShouldBeTrue();

            return Task.FromResult(new SharedReconcileChildBalance.Response(
                request.ChildProfileId,
                CachedBalanceBefore: 12,
                LedgerBalance: 10,
                CachedBalanceAfter: 10,
                WasRepaired: true,
                LatestLedgerEntryId: latestLedgerEntryId,
                LedgerEntryCount: 99,
                VerifiedLedger: request.VerifyLedger));
        }
    }

    private sealed class ThrowingHandler<TRequest, TResponse> : IHandler<TRequest, TResponse>
    {
        public Task<TResponse> Execute(TRequest request, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Boom");
    }

    private sealed class TestProblemMapper : IExceptionProblemMapper
    {
        public bool TryMap(Exception exception, out ProblemDescriptor problem)
        {
            if (exception is InvalidOperationException)
            {
                problem = new ProblemDescriptor(
                    StatusCode: 418,
                    Title: "Mapped",
                    Detail: "Mapped",
                    Code: "mapped_error");
                return true;
            }

            problem = default!;
            return false;
        }
    }
}
