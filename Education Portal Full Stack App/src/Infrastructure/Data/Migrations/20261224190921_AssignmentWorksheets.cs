using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AssignmentWorksheets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssignmentWorksheets",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    AssignmentId = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<int>(type: "integer", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentWorksheets", x => x.Id);
                    table.UniqueConstraint("AK_AssignmentWorksheets_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AssignmentWorksheets_Assignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalSchema: "lms",
                        principalTable: "Assignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssignmentWorksheets_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssignmentWorksheets_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentWorksheets_AssignmentId",
                schema: "lms",
                table: "AssignmentWorksheets",
                column: "AssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentWorksheets_CampusId",
                schema: "lms",
                table: "AssignmentWorksheets",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentWorksheets_SchoolId_AssignmentId",
                schema: "lms",
                table: "AssignmentWorksheets",
                columns: new[] { "SchoolId", "AssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentWorksheets_TenantId_SchoolId",
                schema: "lms",
                table: "AssignmentWorksheets",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "lms"."AssignmentWorksheets" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "lms"."AssignmentWorksheets" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "lms"."AssignmentWorksheets"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "lms"."AssignmentWorksheets"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "lms"."AssignmentWorksheets";
                DROP POLICY IF EXISTS "TenantIsolation" ON "lms"."AssignmentWorksheets";
                ALTER TABLE "lms"."AssignmentWorksheets" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "AssignmentWorksheets",
                schema: "lms");
        }
    }
}
