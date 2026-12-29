using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SettledEmployeeLoans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EmployeeLoanStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[] { 4, "Settled" });

            // Loans already fully recovered become Settled. The table forces row-level security, so the bypass is on for
            // this statement only, inside the migration's transaction.
            migrationBuilder.Sql("""
                SELECT set_config('app.tenant_bypass', 'on', true);
                UPDATE schools."EmployeeLoans" AS l SET "Status" = 4
                WHERE l."Status" = 2
                  AND EXISTS (SELECT 1 FROM schools."EmployeeLoanInstallment" AS i WHERE i."LoanId" = l."Id")
                  AND NOT EXISTS (SELECT 1 FROM schools."EmployeeLoanInstallment" AS i WHERE i."LoanId" = l."Id" AND NOT i."IsRecovered");
                SELECT set_config('app.tenant_bypass', 'off', true);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                SELECT set_config('app.tenant_bypass', 'on', true);
                UPDATE schools."EmployeeLoans" SET "Status" = 2 WHERE "Status" = 4;
                SELECT set_config('app.tenant_bypass', 'off', true);
                """);
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "EmployeeLoanStatuses",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}
