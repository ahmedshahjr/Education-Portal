using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Gives the built-in Parent and Student roles of existing schools the rights their portals need (EDP-19, EDP-62): a parent
    /// reads homework (LMS View) and can ask for leave (Parent communication Create), and a student reads their clubs (Clubs
    /// View). New schools get them from <c>BuiltInRoles</c>. A right is added only where the role has no row for that module,
    /// on the campus scope the role already uses. Create is switched on only on a Parent row that nobody has changed since it
    /// was made, so a school that removed it keeps its choice. Safe to run again. Each school runs with its own
    /// <c>app.tenant_id</c> so row-level security accepts the rows (ADR-026).
    /// </summary>
    public partial class FamilyRoleRightsBackfill : Migration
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
                    SELECT DISTINCT ON (r."Id", m."Id") s.school_id, r."Id", m."Id", p."CampusId", p."AllCampuses", true, false, false, false, false, false, false, false, gen_random_uuid(), now(), now()
                    FROM access."SchoolRoles" AS r
                    JOIN access."RolePermissions" AS p ON p."SchoolRoleId" = r."Id"
                    JOIN modules."Modules" AS m ON (r."Name" = 'Parent' AND m."Code" = 16) OR (r."Name" = 'Student' AND m."Code" = 21)
                    WHERE r."SchoolId" = s.school_id
                      AND r."IsSystem" = true
                      AND NOT EXISTS (
                          SELECT 1 FROM access."RolePermissions" AS e
                          WHERE e."SchoolRoleId" = r."Id" AND e."ModuleId" = m."Id")
                    ORDER BY r."Id", m."Id", p."AllCampuses" DESC, p."Id";

                    UPDATE access."RolePermissions" AS p
                    SET "CanCreate" = true, "LastModified" = now()
                    FROM access."SchoolRoles" AS r, modules."Modules" AS m
                    WHERE p."SchoolRoleId" = r."Id" AND p."ModuleId" = m."Id"
                      AND r."SchoolId" = s.school_id AND r."IsSystem" = true AND r."Name" = 'Parent'
                      AND m."Code" = 10
                      AND p."CanView" = true AND p."CanCreate" = false AND p."LastModified" = p."Created";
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
