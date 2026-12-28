using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Gives every existing school the default grant of each active core or on-by-default module, on its main campus, when the
    /// school has no grant of that module yet (EDP-111). A school gets these grants when it registers (ADR-017, ADR-020), so a
    /// module added to the catalogue later, such as DataLocks and Accounting, is missing from every school that existed before.
    /// The entitlement loader reads grants only from <c>TenantModules</c>, so without these rows every request to the module
    /// is refused with MODULE_NOT_ENABLED. A core module needs a grant like any other module.
    /// The inserts run once per school, with <c>app.tenant_id</c> set to that school's tenant, so row-level security accepts
    /// them (ADR-026). The master tenant, deleted schools and deleted campuses are skipped. Each row is inserted only when the
    /// school has no grant of that module on that campus, so the migration is safe to run again, and a
    /// module the master ended for a school stays off, because its ended row is kept.
    /// </summary>
    public partial class CoreModuleGrantsBackfill : Migration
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

                    INSERT INTO modules."TenantModules" ("SchoolId", "ModuleId", "SubscriptionId", "CampusId", "IsSchoolWide", "Status", "ValidFrom", "ValidTo", "PublicId", "Created", "CreatedBy", "LastModified", "LastModifiedBy")
                    SELECT s.school_id, m."Id", NULL, c."Id", true, 1, now(), NULL, gen_random_uuid(), now(), NULL, now(), NULL
                    FROM modules."Modules" AS m
                    JOIN schools."Campuses" AS c ON c."SchoolId" = s.school_id AND c."Kind" = 1 AND c."IsDeleted" = false
                    WHERE m."IsActive" = true
                      AND (m."IsCore" = true OR m."IsDefaultEnabled" = true)
                      AND NOT EXISTS (
                          SELECT 1 FROM modules."TenantModules" t
                          WHERE t."SchoolId" = s.school_id AND t."ModuleId" = m."Id" AND t."CampusId" = c."Id");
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
            // Data only. Grants are never deleted here: a school may have used the module since, and the master switches
            // modules off instead of removing them.
        }
    }
}
