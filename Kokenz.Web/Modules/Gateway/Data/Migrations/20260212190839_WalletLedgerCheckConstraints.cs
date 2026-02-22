using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class WalletLedgerCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_wallet_walletredemptions_goal_token_cost_non_negative",
                schema: "wallet",
                table: "WalletRedemptions",
                sql: "\"GoalTokenCost\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_wallet_walletredemptions_tokens_charged_valid_range",
                schema: "wallet",
                table: "WalletRedemptions",
                sql: "\"TokensCharged\" IS NULL OR (\"TokensCharged\" >= 0 AND \"TokensCharged\" <= \"GoalTokenCost\")");

            migrationBuilder.AddCheckConstraint(
                name: "CK_wallet_walletledgerentries_balance_after_non_negative",
                schema: "wallet",
                table: "WalletLedgerEntries",
                sql: "\"BalanceAfter\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_wallet_walletaccounts_balance_non_negative",
                schema: "wallet",
                table: "WalletAccounts",
                sql: "\"Balance\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_wallet_walletredemptions_goal_token_cost_non_negative",
                schema: "wallet",
                table: "WalletRedemptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_wallet_walletredemptions_tokens_charged_valid_range",
                schema: "wallet",
                table: "WalletRedemptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_wallet_walletledgerentries_balance_after_non_negative",
                schema: "wallet",
                table: "WalletLedgerEntries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_wallet_walletaccounts_balance_non_negative",
                schema: "wallet",
                table: "WalletAccounts");
        }
    }
}
