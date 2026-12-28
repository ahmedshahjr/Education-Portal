using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnquiryAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnquiryAssessmentKinds",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnquiryAssessmentKinds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EnquiryAssessmentStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnquiryAssessmentStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EnquiryAssessments",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    EnquiryId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ScheduledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Score = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    MaxMarks = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    InterviewerRemarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnquiryAssessments", x => x.Id);
                    table.UniqueConstraint("AK_EnquiryAssessments_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_EnquiryAssessments_MaxMarksPositive", "\"MaxMarks\" > 0");
                    table.CheckConstraint("CK_EnquiryAssessments_ScoreInRange", "\"Score\" IS NULL OR (\"Score\" >= 0 AND \"Score\" <= \"MaxMarks\")");
                    table.ForeignKey(
                        name: "FK_EnquiryAssessments_AdmissionEnquiries_EnquiryId",
                        column: x => x.EnquiryId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionEnquiries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EnquiryAssessments_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnquiryAssessments_EnquiryAssessmentKinds_Kind",
                        column: x => x.Kind,
                        principalSchema: "lookups",
                        principalTable: "EnquiryAssessmentKinds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnquiryAssessments_EnquiryAssessmentStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "EnquiryAssessmentStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnquiryAssessments_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EnquiryAssessments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EnquiryAssessmentKinds",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Test" },
                    { 2, "Interview" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EnquiryAssessmentStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Scheduled" },
                    { 2, "Completed" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryAssessments_CampusId",
                schema: "admissions",
                table: "EnquiryAssessments",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryAssessments_EnquiryId",
                schema: "admissions",
                table: "EnquiryAssessments",
                column: "EnquiryId");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryAssessments_Kind",
                schema: "admissions",
                table: "EnquiryAssessments",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryAssessments_SchoolId_EnquiryId",
                schema: "admissions",
                table: "EnquiryAssessments",
                columns: new[] { "SchoolId", "EnquiryId" });

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryAssessments_Status",
                schema: "admissions",
                table: "EnquiryAssessments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryAssessments_TenantId_SchoolId",
                schema: "admissions",
                table: "EnquiryAssessments",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "admissions"."EnquiryAssessments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "admissions"."EnquiryAssessments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "admissions"."EnquiryAssessments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "admissions"."EnquiryAssessments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "admissions"."EnquiryAssessments";
                DROP POLICY IF EXISTS "TenantIsolation" ON "admissions"."EnquiryAssessments";
                ALTER TABLE "admissions"."EnquiryAssessments" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "EnquiryAssessments",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "EnquiryAssessmentKinds",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "EnquiryAssessmentStatuses",
                schema: "lookups");
        }
    }
}
