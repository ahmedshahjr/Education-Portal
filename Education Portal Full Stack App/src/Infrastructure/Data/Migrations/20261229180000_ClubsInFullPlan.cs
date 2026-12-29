using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds Clubs to the Full plan of a deployed database (EDP-62). Development seeds plans from <c>PricingCatalog</c>, but
    /// only when a plan is missing, and staging and production only get migrations, so their Full plan lacks Clubs. Schools
    /// whose subscription is on the Full plan also get the grant, because a plan's modules are copied to
    /// <c>TenantModules</c> when the subscription is made and are not read again. A school that already has a grant of Clubs,
    /// ended ones included, is left alone. Each added row gets its change audit entry (ADR-016), and the grants are written
    /// with <c>app.tenant_id</c> set to the school's tenant, so row-level security accepts them (ADR-026). Safe to run again.
    /// </summary>
    public partial class ClubsInFullPlan : Migration
    {
        /// <summary>The backfill as SQL. Public so the functional test runs the same statement.</summary>
        public const string BackfillSql = """
            DO $$
            DECLARE
                s RECORD;
                full_plan_id integer;
                clubs_id integer;
            BEGIN
                SELECT "Id" INTO full_plan_id FROM billing."Plans" WHERE "Code" = 'FULL';
                SELECT "Id" INTO clubs_id FROM modules."Modules" WHERE "Code" = 21 AND "IsDeleted" = false;

                IF full_plan_id IS NULL OR clubs_id IS NULL THEN
                    RETURN;
                END IF;

                WITH added AS (
                    INSERT INTO billing."PlanModules" ("PlanId", "ModuleId", "PublicId", "Created", "CreatedBy", "LastModified", "LastModifiedBy")
                    SELECT full_plan_id, clubs_id, gen_random_uuid(), now(), NULL, now(), NULL
                    WHERE NOT EXISTS (
                        SELECT 1 FROM billing."PlanModules" p WHERE p."PlanId" = full_plan_id AND p."ModuleId" = clubs_id)
                    RETURNING "PublicId"
                )
                INSERT INTO audit."ChangeAuditEntries" ("PublicId", "OccurredAt", "ActorUserId", "SchoolId", "EntityType", "EntityId", "Action", "Changes", "TraceId")
                SELECT gen_random_uuid(), now(), NULL, NULL, 'PlanModule', a."PublicId", 1,
                    jsonb_build_array(
                        jsonb_build_object('property', 'PlanId', 'old', NULL, 'new', full_plan_id::text),
                        jsonb_build_object('property', 'ModuleId', 'old', NULL, 'new', clubs_id::text)), NULL
                FROM added AS a;

                FOR s IN
                    SELECT sc."Id" AS school_id, sc."TenantId" AS tenant_id
                    FROM schools."Schools" AS sc
                    WHERE sc."IsMaster" = false AND sc."IsDeleted" = false
                LOOP
                    PERFORM set_config('app.tenant_id', s.tenant_id::text, true);

                    WITH added AS (
                        INSERT INTO modules."TenantModules" ("SchoolId", "ModuleId", "SubscriptionId", "CampusId", "IsSchoolWide", "Status", "ValidFrom", "ValidTo", "PublicId", "Created", "CreatedBy", "LastModified", "LastModifiedBy")
                        SELECT s.school_id, clubs_id, sub."Id", c."Id", true,
                            CASE WHEN sub."Status" = 4 THEN 2 ELSE 1 END,
                            CASE WHEN now() < sub."EndDate" THEN now() ELSE sub."StartDate" END,
                            sub."EndDate", gen_random_uuid(), now(), NULL, now(), NULL
                        FROM billing."Subscriptions" AS sub
                        JOIN schools."Campuses" AS c ON c."SchoolId" = sub."SchoolId" AND c."Kind" = 1 AND c."IsDeleted" = false
                        WHERE sub."SchoolId" = s.school_id AND sub."PlanId" = full_plan_id AND sub."Status" <> 5
                          AND NOT EXISTS (
                              SELECT 1 FROM modules."TenantModules" t
                              WHERE t."SchoolId" = s.school_id AND t."ModuleId" = clubs_id AND t."CampusId" = c."Id")
                        RETURNING "PublicId", "Status"
                    )
                    INSERT INTO audit."ChangeAuditEntries" ("PublicId", "OccurredAt", "ActorUserId", "SchoolId", "EntityType", "EntityId", "Action", "Changes", "TraceId")
                    SELECT gen_random_uuid(), now(), NULL, s.school_id, 'TenantModule', a."PublicId", 1,
                        jsonb_build_array(
                            jsonb_build_object('property', 'ModuleId', 'old', NULL, 'new', clubs_id::text),
                            jsonb_build_object('property', 'Status', 'old', NULL, 'new', CASE WHEN a."Status" = 2 THEN 'Suspended' ELSE 'Active' END)), NULL
                    FROM added AS a;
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
            // Data only. Grants are never deleted here: a school may have used the module since, and the master removes a
            // module from a plan or a school in the app instead.
        }
    }
}
