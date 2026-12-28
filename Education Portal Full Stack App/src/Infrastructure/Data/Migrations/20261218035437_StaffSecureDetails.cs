using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffSecureDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IbanBlindIndex",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IbanEncrypted",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IbanLast4",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegionalStaffIdEncrypted",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegionalStaffIdLast4",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 68, "StaffSecureDetailsChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_SchoolId_IbanBlindIndex",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "SchoolId", "IbanBlindIndex" },
                unique: true,
                filter: "\"IbanBlindIndex\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StaffProfiles_SchoolId_IbanBlindIndex",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 68);

            migrationBuilder.DropColumn(
                name: "IbanBlindIndex",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "IbanEncrypted",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "IbanLast4",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "RegionalStaffIdEncrypted",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "RegionalStaffIdLast4",
                schema: "schools",
                table: "StaffProfiles");
        }
    }
}
