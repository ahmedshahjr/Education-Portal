using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnquiryCodeAndOfficer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScheduledFor",
                schema: "admissions",
                table: "EnquiryFollowUps",
                type: "timestamp with time zone",
                nullable: true);

            // Existing enquiries get their real code, in submission order per school (ENQ-YYYY-NNNN, the year of submission).
            // Nothing is a placeholder: the column becomes NOT NULL only after every row has its code, so the unique index holds.
            migrationBuilder.AddColumn<string>(
                name: "Code",
                schema: "admissions",
                table: "AdmissionEnquiries",
                type: "character varying(13)",
                maxLength: 13,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE admissions."AdmissionEnquiries" AS e
                SET "Code" = numbered.code
                FROM (
                    SELECT "Id",
                           'ENQ-' || to_char("SubmittedAt" AT TIME ZONE 'UTC', 'YYYY') || '-'
                           || lpad(row_number() OVER (PARTITION BY "SchoolId" ORDER BY "SubmittedAt", "Id")::text, 4, '0') AS code
                    FROM admissions."AdmissionEnquiries"
                ) AS numbered
                WHERE e."Id" = numbered."Id";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "admissions",
                table: "AdmissionEnquiries",
                type: "character varying(13)",
                maxLength: 13,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(13)",
                oldMaxLength: 13,
                oldNullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateOfBirth",
                schema: "admissions",
                table: "AdmissionEnquiries",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryFollowUps_EnquiryId_ScheduledFor",
                schema: "admissions",
                table: "EnquiryFollowUps",
                columns: new[] { "EnquiryId", "ScheduledFor" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionEnquiries_SchoolId_Code",
                schema: "admissions",
                table: "AdmissionEnquiries",
                columns: new[] { "SchoolId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EnquiryFollowUps_EnquiryId_ScheduledFor",
                schema: "admissions",
                table: "EnquiryFollowUps");

            migrationBuilder.DropIndex(
                name: "IX_AdmissionEnquiries_SchoolId_Code",
                schema: "admissions",
                table: "AdmissionEnquiries");

            migrationBuilder.DropColumn(
                name: "ScheduledFor",
                schema: "admissions",
                table: "EnquiryFollowUps");

            migrationBuilder.DropColumn(
                name: "Code",
                schema: "admissions",
                table: "AdmissionEnquiries");

            migrationBuilder.DropColumn(
                name: "DateOfBirth",
                schema: "admissions",
                table: "AdmissionEnquiries");
        }
    }
}
