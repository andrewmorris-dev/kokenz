using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.EntityFrameworkCore;
using SharedChildProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileCreated;

namespace Kokenz.Web.Modules.Wallet.App.Profiles.Events;

/// <summary>
/// Creates a wallet account when a child profile is created.
/// </summary>
public sealed class ChildProfileCreatedHandler(IModuleDb db) : IEventHandler<SharedChildProfileCreated>
{
    public async Task Handle(SharedChildProfileCreated @event, CancellationToken cancellationToken)
    {
        if (@event.HouseholdId == Guid.Empty || @event.ProfileId == Guid.Empty)
        {
            return;
        }

        var exists = await db.WalletAccounts.AnyAsync(
            candidate => candidate.HouseholdId == @event.HouseholdId
                         && candidate.ChildProfileId == @event.ProfileId,
            cancellationToken);

        if (exists)
        {
            return;
        }

        db.WalletAccounts.Add(WalletAccount.Create(@event.HouseholdId, @event.ProfileId));
        await db.SaveChangesAsync(cancellationToken);
    }
}

