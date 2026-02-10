using FluentValidation;
using Kokenz.Web.Modules.Wallet.App.Problems;
using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Ledger;

internal sealed class AdjustChildTokens : Kokenz.Web.Shared.Wallet.Ledger.AdjustChildTokens
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(int Amount, string Reason, string? ReferenceType, Guid? ReferenceId);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/wallet/ledger/children/{childProfileId:guid}/adjustments", async (
                    HandlerInvoker handler,
                    Guid childProfileId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var request = new Request(
                        childProfileId,
                        body.Amount,
                        body.Reason,
                        body.ReferenceType,
                        body.ReferenceId);

                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<AdjustChildTokens>()
                .WithTags(nameof(Wallet))
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var actorProfileId = RequireProfileId();

            var childProfileId = request.ChildProfileId;

            var account = await db.WalletAccounts
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.ChildProfileId == childProfileId,
                    cancellationToken);

            if (account is null)
            {
                account = WalletAccount.Create(householdId, childProfileId);
                db.WalletAccounts.Add(account);
            }

            var currentBalance = account.Balance;

            int balanceAfter;
            checked
            {
                balanceAfter = currentBalance + request.Amount;
            }

            if (balanceAfter < 0)
            {
                throw new InsufficientTokenBalanceException(householdId, childProfileId, currentBalance, request.Amount);
            }

            account.ApplyDelta(request.Amount);

            var entry = WalletLedgerEntry.Create(
                householdId,
                childProfileId,
                actorProfileId,
                WalletLedgerEntryTypes.Adjustment,
                request.Amount,
                request.Reason,
                DateTimeOffset.UtcNow,
                balanceAfter,
                request.ReferenceType,
                request.ReferenceId);

            db.WalletLedgerEntries.Add(entry);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(entry.Id, account.Balance);
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }

        private Guid RequireProfileId()
        {
            if (Context.ProfileId is not { } profileId || profileId == Guid.Empty)
            {
                throw new InvalidOperationException("Active profile context is required.");
            }

            return profileId;
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.ChildProfileId)
                .NotEmpty();

            RuleFor(request => request.Amount)
                .NotEqual(0);

            RuleFor(request => request.Reason)
                .NotEmpty()
                .Must(reason => !string.IsNullOrWhiteSpace(reason))
                .MaximumLength(WalletLedgerEntry.Rules.ReasonMaxLength);

            When(request => request.ReferenceType is not null, () =>
            {
                RuleFor(request => request.ReferenceType)
                    .NotEmpty()
                    .Must(value => !string.IsNullOrWhiteSpace(value))
                    .MaximumLength(WalletLedgerEntry.Rules.ReferenceTypeMaxLength);

                RuleFor(request => request.ReferenceId)
                    .NotNull()
                    .Must(value => value is { } guid && guid != Guid.Empty);
            });

            When(request => request.ReferenceId is not null, () =>
            {
                RuleFor(request => request.ReferenceType)
                    .NotNull();
            });
        }
    }
}
