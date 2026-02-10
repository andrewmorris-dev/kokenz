using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class WalletTokenLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "wallet");

            migrationBuilder.CreateTable(
                name: "WalletAccounts",
                schema: "wallet",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Balance = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    LastModifiedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    InactivatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    InactivatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WalletAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WalletLedgerEntries",
                schema: "wallet",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Amount = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    OccurredOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    BalanceAfter = table.Column<int>(type: "integer", nullable: false),
                    ReferenceType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ReferenceId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    LastModifiedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    InactivatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    InactivatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WalletLedgerEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WalletAccounts_ChildProfileId",
                schema: "wallet",
                table: "WalletAccounts",
                column: "ChildProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletAccounts_HouseholdId",
                schema: "wallet",
                table: "WalletAccounts",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletAccounts_HouseholdId_ChildProfileId",
                schema: "wallet",
                table: "WalletAccounts",
                columns: new[] { "HouseholdId", "ChildProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WalletLedgerEntries_ChildProfileId",
                schema: "wallet",
                table: "WalletLedgerEntries",
                column: "ChildProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletLedgerEntries_HouseholdId",
                schema: "wallet",
                table: "WalletLedgerEntries",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletLedgerEntries_HouseholdId_ChildProfileId_OccurredOnUtc",
                schema: "wallet",
                table: "WalletLedgerEntries",
                columns: new[] { "HouseholdId", "ChildProfileId", "OccurredOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WalletLedgerEntries_ReferenceType_ReferenceId",
                schema: "wallet",
                table: "WalletLedgerEntries",
                columns: new[] { "ReferenceType", "ReferenceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WalletAccounts",
                schema: "wallet");

            migrationBuilder.DropTable(
                name: "WalletLedgerEntries",
                schema: "wallet");
        }
    }
}
