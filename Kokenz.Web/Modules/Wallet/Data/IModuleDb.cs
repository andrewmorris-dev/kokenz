using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => nameof(Wallet).ToLower();

    DbSet<WalletAccount> WalletAccounts { get; }
    DbSet<WalletLedgerEntry> WalletLedgerEntries { get; }
    DbSet<WalletRedemption> WalletRedemptions { get; }
}
