using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds the audit events for reopened mark sheets and results taken back (EDP-36, EDP-37), and gives the built-in roles that pick a
    /// campus on their screens the View right on the Campuses module, which they were created without. The right is added
    /// once per role, with the campus scope of the role's other rights and with <c>app.tenant_id</c> set to the school's tenant, so
    /// row-level security accepts it (ADR-026). A role that already has a right on the module keeps it as it is, so the statement is safe to run again.
    /// </summary>
    public partial class ExamCorrectionsAndRoleCampusView : Migration
    {
        /// <summary>The backfill as SQL. Public so the functional test runs the same statement.</summary>
        public const string BackfillSql = """
            DO $$
            DECLARE
                s RECORD;
            BEGIN
                FOR s IN
                    SELECT sc."Id" AS school_id, sc."TenantId" AS tenant_id
                    FROM schools."Schools" AS sc
                    WHERE sc."IsMaster" = false AND sc."IsDeleted" = false
                LOOP
                    PERFORM set_config('app.tenant_id', s.tenant_id::text, true);

                    INSERT INTO access."RolePermissions" ("SchoolId", "SchoolRoleId", "ModuleId", "CampusId", "AllCampuses", "CanView", "CanCreate", "CanEdit", "CanDelete", "CanApprove", "CanExport", "CanViewHistory", "CanUnmask", "PublicId", "Created", "LastModified")
                    SELECT DISTINCT ON (r."Id") s.school_id, r."Id", m."Id", p."CampusId", p."AllCampuses", true, false, false, false, false, false, false, false, gen_random_uuid(), now(), now()
                    FROM access."SchoolRoles" AS r
                    JOIN access."RolePermissions" AS p ON p."SchoolRoleId" = r."Id"
                    JOIN modules."Modules" AS m ON m."Code" = 2
                    WHERE r."SchoolId" = s.school_id
                      AND r."IsSystem" = true
                      AND r."Name" IN ('Academic Coordinator', 'Admissions Officer', 'Accountant', 'HR Manager')
                      AND NOT EXISTS (
                          SELECT 1 FROM access."RolePermissions" AS e
                          WHERE e."SchoolRoleId" = r."Id" AND e."ModuleId" = m."Id")
                    ORDER BY r."Id", p."AllCampuses" DESC, p."Id";
                END LOOP;

                PERFORM set_config('app.tenant_id', '', true);
            END $$;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 89, "MarkSheetReopened" },
                    { 90, "ExamTermUnpublished" }
                });

            migrationBuilder.Sql(BackfillSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The added rights stay: a school may have changed them since.
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 89);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 90);
        }
    }
}
