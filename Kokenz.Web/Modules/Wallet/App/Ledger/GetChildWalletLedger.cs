using FluentValidation;
using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Shared.Wallet.Ledger;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Ledger;

internal sealed class GetChildWalletLedger : Kokenz.Web.Shared.Wallet.Ledger.GetChildWalletLedger
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/wallet/ledger/children/{childProfileId:guid}", async (
                    HandlerInvoker handler,
                    Guid childProfileId,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(
                        new Request(childProfileId, take ?? 50),
                        cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetChildWalletLedger>()
                .WithTags(nameof(Wallet))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDbReadOnly db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var childProfileId = request.ChildProfileId;

            var account = await db.WalletAccounts.AsNoTracking()
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.ChildProfileId == childProfileId,
                    cancellationToken);
            
            var balance = account?.Balance ?? 0;

            var take = request.Take <= 0 ? 50 : request.Take;

            var entries = await db.WalletLedgerEntries.AsNoTracking()
                .Where(entry => entry.HouseholdId == householdId && entry.ChildProfileId == childProfileId)
                .OrderByDescending(entry => entry.OccurredOnUtc)
                .ThenByDescending(entry => entry.Id)
                .Take(take)
                .Select(entry => new WalletLedgerEntryItem(
                    entry.Id,
                    entry.EntryType,
                    entry.Amount,
                    entry.BalanceAfter,
                    entry.Reason,
                    entry.ActorProfileId,
                    entry.OccurredOnUtc,
                    entry.ReferenceType,
                    entry.ReferenceId))
                .ToListAsync(cancellationToken);

            var response = new Response(new WalletLedgerResponse(childProfileId, balance, entries));
            return response;
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.ChildProfileId)
                .NotEmpty();

            RuleFor(request => request.Take)
                .GreaterThan(0)
                .LessThanOrEqualTo(200);
        }
    }
}
