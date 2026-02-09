using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlanningGoalScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByProfileId",
                schema: "planning",
                table: "Goals",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "HouseholdId",
                schema: "planning",
                table: "Goals",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Goals_HouseholdId",
                schema: "planning",
                table: "Goals",
                column: "HouseholdId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Goals_HouseholdId",
                schema: "planning",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "CreatedByProfileId",
                schema: "planning",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "HouseholdId",
                schema: "planning",
                table: "Goals");
        }
    }
}
