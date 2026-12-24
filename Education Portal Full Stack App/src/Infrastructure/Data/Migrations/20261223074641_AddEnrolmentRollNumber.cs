using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEnrolmentRollNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrolments_ClassOfferingId",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.AddColumn<string>(
                name: "RollNumber",
                schema: "academics",
                table: "Enrolments",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_ClassOfferingId_RollNumber",
                schema: "academics",
                table: "Enrolments",
                columns: new[] { "ClassOfferingId", "RollNumber" },
                unique: true,
                filter: "\"RollNumber\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrolments_ClassOfferingId_RollNumber",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.DropColumn(
                name: "RollNumber",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_ClassOfferingId",
                schema: "academics",
                table: "Enrolments",
                column: "ClassOfferingId");
        }
    }
}
