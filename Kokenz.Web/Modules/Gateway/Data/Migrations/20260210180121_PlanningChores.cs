using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlanningChores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChoreAssignments",
                schema: "planning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TokenAmount = table.Column<int>(type: "integer", nullable: false),
                    RequiresApproval = table.Column<bool>(type: "boolean", nullable: false),
                    RecurrenceUnit = table.Column<int>(type: "integer", nullable: false),
                    RecurrenceInterval = table.Column<int>(type: "integer", nullable: false),
                    Weekdays = table.Column<int>(type: "integer", nullable: false),
                    FirstDueAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpensBeforeDueMinutes = table.Column<int>(type: "integer", nullable: false),
                    ClosesAfterDueMinutes = table.Column<int>(type: "integer", nullable: false),
                    EndsOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("PK_ChoreAssignments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChoreOccurrences",
                schema: "planning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChoreName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TokenAmount = table.Column<int>(type: "integer", nullable: false),
                    RequiresApproval = table.Column<bool>(type: "boolean", nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpensAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosesAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CompletedByProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecidedByProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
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
                    table.PrimaryKey("PK_ChoreOccurrences", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChoreAssignments_ChildProfileId",
                schema: "planning",
                table: "ChoreAssignments",
                column: "ChildProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ChoreAssignments_HouseholdId",
                schema: "planning",
                table: "ChoreAssignments",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_ChoreAssignments_HouseholdId_ChildProfileId",
                schema: "planning",
                table: "ChoreAssignments",
                columns: new[] { "HouseholdId", "ChildProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_ChoreOccurrences_AssignmentId",
                schema: "planning",
                table: "ChoreOccurrences",
                column: "AssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ChoreOccurrences_AssignmentId_DueAtUtc",
                schema: "planning",
                table: "ChoreOccurrences",
                columns: new[] { "AssignmentId", "DueAtUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChoreOccurrences_ChildProfileId",
                schema: "planning",
                table: "ChoreOccurrences",
                column: "ChildProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ChoreOccurrences_HouseholdId",
                schema: "planning",
                table: "ChoreOccurrences",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_ChoreOccurrences_HouseholdId_ChildProfileId_Status",
                schema: "planning",
                table: "ChoreOccurrences",
                columns: new[] { "HouseholdId", "ChildProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ChoreOccurrences_HouseholdId_Status",
                schema: "planning",
                table: "ChoreOccurrences",
                columns: new[] { "HouseholdId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChoreAssignments",
                schema: "planning");

            migrationBuilder.DropTable(
                name: "ChoreOccurrences",
                schema: "planning");
        }
    }
}
