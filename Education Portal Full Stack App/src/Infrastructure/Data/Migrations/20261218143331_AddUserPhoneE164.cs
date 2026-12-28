using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPhoneE164 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhoneE164",
                schema: "schools",
                table: "UserDetails",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDetails_SchoolId_PhoneE164",
                schema: "schools",
                table: "UserDetails",
                columns: new[] { "SchoolId", "PhoneE164" });

            // Fills the column for the phones already stored in international form (+ then digits, spaces, brackets and hyphens),
            // with the same 7 to 15 digit rule and non-zero first digit as ContactRules.NormalizeE164. Other numbers stay empty
            // until the person is saved again. Row-level security (ADR-026) can hide rows from a migration, so this may update
            // fewer rows than exist; the save path fills the rest.
            migrationBuilder.Sql(@"
UPDATE schools.""UserDetails""
SET ""PhoneE164"" = '+' || regexp_replace(""Phone"", '[^0-9]', '', 'g')
WHERE ""Phone"" ~ '^\+[0-9 ()\-]*[0-9][0-9 ()\-]*$'
  AND length(regexp_replace(""Phone"", '[^0-9]', '', 'g')) BETWEEN 7 AND 15
  AND left(regexp_replace(""Phone"", '[^0-9]', '', 'g'), 1) <> '0';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDetails_SchoolId_PhoneE164",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "PhoneE164",
                schema: "schools",
                table: "UserDetails");
        }
    }
}
