using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InventoryDisposalReasonAndSingleCustodian : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RetirementReason",
                schema: "schools",
                table: "InventoryUnits",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetCustodyLogs_InventoryUnitId",
                schema: "schools",
                table: "AssetCustodyLogs",
                column: "InventoryUnitId",
                unique: true,
                filter: "\"ReturnedOn\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssetCustodyLogs_InventoryUnitId",
                schema: "schools",
                table: "AssetCustodyLogs");

            migrationBuilder.DropColumn(
                name: "RetirementReason",
                schema: "schools",
                table: "InventoryUnits");
        }
    }
}
