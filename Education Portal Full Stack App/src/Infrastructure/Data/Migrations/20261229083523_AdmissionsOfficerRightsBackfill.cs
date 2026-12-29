using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Gives the built-in Admissions Officer role of existing schools its starting rights (EDP-7). The role was first created
    /// with none, and adding the built-in roles again skips a role that is there, so those schools' officers saw no menus.
    /// Only a role with no right at all is filled: View, Create and Edit on Admissions and Students, and View on Campuses,
    /// on every campus, as <c>BuiltInRoles</c> gives a new school. A role with any right is the school's own choice and is
    /// left alone. Safe to run again. Each school runs with its own <c>app.tenant_id</c> so row-level security accepts the
    /// rows (ADR-026).
    /// </summary>
    public partial class AdmissionsOfficerRightsBackfill : Migration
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
                    SELECT s.school_id, r."Id", m."Id", c."Id", true, true, m."Code" <> 2, m."Code" <> 2, false, false, false, false, false, gen_random_uuid(), now(), now()
                    FROM access."SchoolRoles" AS r
                    JOIN modules."Modules" AS m ON m."Code" IN (2, 5, 7)
                    JOIN schools."Campuses" AS c ON c."SchoolId" = r."SchoolId" AND c."Kind" = 1 AND c."IsDeleted" = false
                    WHERE r."SchoolId" = s.school_id
                      AND r."IsSystem" = true
                      AND r."Name" = 'Admissions Officer'
                      AND NOT EXISTS (
                          SELECT 1 FROM access."RolePermissions" AS e
                          WHERE e."SchoolRoleId" = r."Id");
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
