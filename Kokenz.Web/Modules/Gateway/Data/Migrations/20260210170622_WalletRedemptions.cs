using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class WalletRedemptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WalletRedemptions",
                schema: "wallet",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    GoalId = table.Column<Guid>(type: "uuid", nullable: false),
                    GoalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GoalTokenCost = table.Column<int>(type: "integer", nullable: false),
                    RedemptionRequiresApproval = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DecidedByProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    TokensCharged = table.Column<int>(type: "integer", nullable: true),
                    LedgerEntryId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_WalletRedemptions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WalletRedemptions_ChildProfileId",
                schema: "wallet",
                table: "WalletRedemptions",
                column: "ChildProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletRedemptions_HouseholdId",
                schema: "wallet",
                table: "WalletRedemptions",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletRedemptions_HouseholdId_ChildProfileId_CreatedOn",
                schema: "wallet",
                table: "WalletRedemptions",
                columns: new[] { "HouseholdId", "ChildProfileId", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_WalletRedemptions_HouseholdId_ChildProfileId_Status",
                schema: "wallet",
                table: "WalletRedemptions",
                columns: new[] { "HouseholdId", "ChildProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WalletRedemptions_HouseholdId_Status",
                schema: "wallet",
                table: "WalletRedemptions",
                columns: new[] { "HouseholdId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WalletRedemptions",
                schema: "wallet");
        }
    }
}
