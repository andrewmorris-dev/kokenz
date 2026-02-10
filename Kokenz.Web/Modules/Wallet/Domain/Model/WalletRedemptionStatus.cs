namespace Kokenz.Web.Modules.Wallet.Domain.Model;

/// <summary>
/// Processing status for a goal redemption within the token ledger.
/// </summary>
public enum WalletRedemptionStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

