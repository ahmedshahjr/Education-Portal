using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Puts Inventory in the Full plan of a database that was seeded before the module existed (EDP-20). The seeder only adds
    /// plans that are missing, so <c>PricingCatalog</c> alone never reaches an existing plan. A change entry is written for
    /// the added row, as for any plan change (ADR-016). Safe to run again. Existing subscriptions are not changed: they get
    /// the module when the master next changes their plan or modules.
    /// </summary>
    public partial class InventoryInFullPlan : Migration
    {
        /// <summary>The change as SQL. Public so the functional test runs the same statement. 20 is <c>ModuleCode.Inventory</c>.</summary>
        public const string AddSql = """
            WITH added AS (
                INSERT INTO billing."PlanModules" ("PlanId", "ModuleId", "PublicId", "Created", "CreatedBy", "LastModified", "LastModifiedBy")
                SELECT p."Id", m."Id", gen_random_uuid(), now(), NULL, now(), NULL
                FROM billing."Plans" AS p
                JOIN modules."Modules" AS m ON m."Code" = 20 AND m."IsDeleted" = false AND m."IsCore" = false
                WHERE p."Code" = 'FULL' AND p."IsDeleted" = false
                  AND NOT EXISTS (SELECT 1 FROM billing."PlanModules" AS x WHERE x."PlanId" = p."Id" AND x."ModuleId" = m."Id")
                RETURNING "PublicId", "PlanId", "ModuleId"
            )
            INSERT INTO audit."ChangeAuditEntries" ("PublicId", "OccurredAt", "ActorUserId", "SchoolId", "EntityType", "EntityId", "Action", "Changes", "TraceId")
            SELECT gen_random_uuid(), now(), NULL, NULL, 'PlanModule', a."PublicId", 1,
                   jsonb_build_array(
                       jsonb_build_object('property', 'PlanId', 'old', NULL, 'new', a."PlanId"::text),
                       jsonb_build_object('property', 'ModuleId', 'old', NULL, 'new', a."ModuleId"::text)),
                   NULL
            FROM added AS a;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(AddSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data only. The master may have kept or changed the plan since, so nothing is removed.
        }
    }
}
