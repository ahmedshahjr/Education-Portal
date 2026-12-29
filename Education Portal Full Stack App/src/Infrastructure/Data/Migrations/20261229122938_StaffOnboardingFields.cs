using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffOnboardingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BiometricPin",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Certifications",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_SchoolId_BiometricPin",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "SchoolId", "BiometricPin" },
                unique: true,
                filter: "\"BiometricPin\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StaffProfiles_SchoolId_BiometricPin",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "BiometricPin",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "Certifications",
                schema: "schools",
                table: "StaffProfiles");
        }
    }
}
