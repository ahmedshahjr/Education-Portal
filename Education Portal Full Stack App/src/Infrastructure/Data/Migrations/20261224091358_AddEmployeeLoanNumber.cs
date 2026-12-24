using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeLoanNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LoanNumber",
                schema: "schools",
                table: "EmployeeLoans",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            // Existing loans get the number the request would have given them: LN-{campus code}-{sequence within the school}.
            // The migration runs as the system, not as a school, so it opens the tenant bypass for this transaction only
            // (the same setting the row-level security policies read); no request path does this.
            migrationBuilder.Sql(
                """
                SELECT set_config('app.tenant_bypass', 'on', true);

                UPDATE schools."EmployeeLoans" AS l
                SET "LoanNumber" = 'LN-' || c."Code" || '-' || lpad(n.seq::text, 4, '0')
                FROM (
                    SELECT "Id", row_number() OVER (PARTITION BY "SchoolId" ORDER BY "Id") AS seq
                    FROM schools."EmployeeLoans"
                ) AS n,
                schools."Campuses" AS c
                WHERE n."Id" = l."Id" AND c."Id" = l."CampusId";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoans_SchoolId_LoanNumber",
                schema: "schools",
                table: "EmployeeLoans",
                columns: new[] { "SchoolId", "LoanNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeeLoans_SchoolId_LoanNumber",
                schema: "schools",
                table: "EmployeeLoans");

            migrationBuilder.DropColumn(
                name: "LoanNumber",
                schema: "schools",
                table: "EmployeeLoans");
        }
    }
}
