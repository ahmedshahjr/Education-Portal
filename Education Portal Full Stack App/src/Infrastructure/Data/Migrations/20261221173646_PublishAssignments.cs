using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PublishAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "lms");

            migrationBuilder.CreateTable(
                name: "AssignmentSubmissionModes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentSubmissionModes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Assignments",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Instructions = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SubmissionMode = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.UniqueConstraint("AK_Assignments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_Assignments_AssignmentSubmissionModes_SubmissionMode",
                        column: x => x.SubmissionMode,
                        principalSchema: "lookups",
                        principalTable: "AssignmentSubmissionModes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "academics",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "AssignmentSubmissionModes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "PhysicalNotebook" },
                    { 2, "DigitalUpload" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_CampusId",
                schema: "lms",
                table: "Assignments",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_CourseId",
                schema: "lms",
                table: "Assignments",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_SchoolId_CourseId_PublishedAt",
                schema: "lms",
                table: "Assignments",
                columns: new[] { "SchoolId", "CourseId", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_SubmissionMode",
                schema: "lms",
                table: "Assignments",
                column: "SubmissionMode");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_TenantId_SchoolId",
                schema: "lms",
                table: "Assignments",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "lms"."Assignments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "lms"."Assignments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "lms"."Assignments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "lms"."Assignments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Assignments",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "AssignmentSubmissionModes",
                schema: "lookups");
        }
    }
}
