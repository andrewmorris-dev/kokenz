namespace Kokenz.Web.Modules.Wallet.Domain.Model;

/// <summary>
/// Stable ledger entry type identifiers persisted in the database and returned via APIs.
/// </summary>
public static class WalletLedgerEntryTypes
{
    public const string Adjustment = "adjustment";
    public const string Earned = "earned";
    public const string Spent = "spent";
}

