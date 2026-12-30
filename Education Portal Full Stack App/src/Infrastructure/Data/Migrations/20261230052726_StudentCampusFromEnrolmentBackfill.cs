using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Gives students who were enrolled from an admission enquiry their campus (EDP-8). Approval did not record it, so campus
    /// filters, such as the households list, left them out. Only a student with no campus at all is touched, and gets the
    /// campus of their latest enrolment. Safe to run again. Each school runs with its own <c>app.tenant_id</c> so row-level
    /// security accepts the rows (ADR-026).
    /// </summary>
    public partial class StudentCampusFromEnrolmentBackfill : Migration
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

                    INSERT INTO access."UserCampuses" ("SchoolId", "UserDetailsId", "CampusId", "PublicId", "Created", "LastModified")
                    SELECT DISTINCT ON (u."Id") s.school_id, u."Id", o."CampusId", gen_random_uuid(), now(), now()
                    FROM schools."UserDetails" AS u
                    JOIN academics."Enrolments" AS e ON e."StudentUserDetailsId" = u."Id"
                    JOIN schools."ClassOfferings" AS o ON o."Id" = e."ClassOfferingId"
                    WHERE u."SchoolId" = s.school_id
                      AND u."UserType" = 4
                      AND u."IsDeleted" = false
                      AND NOT EXISTS (SELECT 1 FROM access."UserCampuses" AS c WHERE c."UserDetailsId" = u."Id")
                    ORDER BY u."Id", e."Id" DESC;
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
            // The added memberships stay: they can't be told apart from ones staff set.
        }
    }
}
