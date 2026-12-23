using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentAdmissionNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdmissionNumber",
                schema: "schools",
                table: "UserDetails",
                type: "character varying(18)",
                maxLength: 18,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDetails_SchoolId_AdmissionNumber",
                schema: "schools",
                table: "UserDetails",
                columns: new[] { "SchoolId", "AdmissionNumber" },
                unique: true,
                filter: "\"AdmissionNumber\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDetails_SchoolId_AdmissionNumber",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "AdmissionNumber",
                schema: "schools",
                table: "UserDetails");
        }
    }
}
