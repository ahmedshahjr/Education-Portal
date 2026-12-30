using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Gives the built-in Accountant role of existing schools its Accounting rights (EDP-12, EDP-46). The role was created
    /// before the module, and adding the built-in roles again skips a role that is there, so those schools' accountants were
    /// refused. A role gets View, Create, Edit and Export on every campus, as <c>BuiltInRoles</c> gives a new school. Only a
    /// built-in role that still has its Fees rights and no Accounting row is filled: any other is the school's own choice.
    /// Safe to run again. Each school runs with its own <c>app.tenant_id</c> so row-level security accepts the rows
    /// (ADR-026).
    /// </summary>
    public partial class AccountantRightsBackfill : Migration
    {
        /// <summary>The backfill as SQL. Public so the functional test runs the same statement. 9 is Fees, 19 Accounting.</summary>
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
                    SELECT s.school_id, r."Id", m."Id", c."Id", true, true, true, true, false, false, true, false, false, gen_random_uuid(), now(), now()
                    FROM access."SchoolRoles" AS r
                    JOIN modules."Modules" AS m ON m."Code" = 19 AND m."IsDeleted" = false
                    JOIN schools."Campuses" AS c ON c."SchoolId" = r."SchoolId" AND c."Kind" = 1 AND c."IsDeleted" = false
                    WHERE r."SchoolId" = s.school_id
                      AND r."IsSystem" = true
                      AND r."IsDeleted" = false
                      AND r."Name" = 'Accountant'
                      AND EXISTS (
                          SELECT 1 FROM access."RolePermissions" AS f
                          JOIN modules."Modules" AS fm ON fm."Id" = f."ModuleId" AND fm."Code" = 9
                          WHERE f."SchoolRoleId" = r."Id")
                      AND NOT EXISTS (
                          SELECT 1 FROM access."RolePermissions" AS e
                          WHERE e."SchoolRoleId" = r."Id" AND e."ModuleId" = m."Id");
                END LOOP;

                PERFORM set_config('app.tenant_id', '', true);
            END $$;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(BackfillSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The added rights stay: a school may have changed them since.
        }
    }
}
