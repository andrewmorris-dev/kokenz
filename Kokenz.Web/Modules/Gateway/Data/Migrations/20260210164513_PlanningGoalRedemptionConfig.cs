using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlanningGoalRedemptionConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RedemptionRequiresApproval",
                schema: "planning",
                table: "Goals",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "TokenCost",
                schema: "planning",
                table: "Goals",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RedemptionRequiresApproval",
                schema: "planning",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "TokenCost",
                schema: "planning",
                table: "Goals");
        }
    }
}
