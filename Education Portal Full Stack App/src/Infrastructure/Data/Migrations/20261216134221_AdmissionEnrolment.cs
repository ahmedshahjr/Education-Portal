using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdmissionEnrolment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Version",
                schema: "schools",
                table: "ClassOfferings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "EnrolledUserDetailsId",
                schema: "admissions",
                table: "AdmissionEnquiries",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                schema: "admissions",
                table: "AdmissionEnquiries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionEnquiries_EnrolledUserDetailsId",
                schema: "admissions",
                table: "AdmissionEnquiries",
                column: "EnrolledUserDetailsId");

            migrationBuilder.AddForeignKey(
                name: "FK_AdmissionEnquiries_UserDetails_EnrolledUserDetailsId",
                schema: "admissions",
                table: "AdmissionEnquiries",
                column: "EnrolledUserDetailsId",
                principalSchema: "schools",
                principalTable: "UserDetails",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdmissionEnquiries_UserDetails_EnrolledUserDetailsId",
                schema: "admissions",
                table: "AdmissionEnquiries");

            migrationBuilder.DropIndex(
                name: "IX_AdmissionEnquiries_EnrolledUserDetailsId",
                schema: "admissions",
                table: "AdmissionEnquiries");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "schools",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "EnrolledUserDetailsId",
                schema: "admissions",
                table: "AdmissionEnquiries");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "admissions",
                table: "AdmissionEnquiries");
        }
    }
}
