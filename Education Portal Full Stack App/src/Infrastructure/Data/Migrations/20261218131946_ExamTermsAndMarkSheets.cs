using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExamTermsAndMarkSheets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "exams");

            migrationBuilder.CreateTable(
                name: "ExamTerms",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    GradingScaleId = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamTerms", x => x.Id);
                    table.UniqueConstraint("AK_ExamTerms_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_ExamTerms_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamTerms_GradingScales_GradingScaleId",
                        column: x => x.GradingScaleId,
                        principalSchema: "academics",
                        principalTable: "GradingScales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamTerms_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MarkSheetStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkSheetStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExamPapers",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    ExamTermId = table.Column<int>(type: "integer", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    AssessmentId = table.Column<int>(type: "integer", nullable: false),
                    PaperDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PassingMarks = table.Column<decimal>(type: "numeric", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamPapers", x => x.Id);
                    table.UniqueConstraint("AK_ExamPapers_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_ExamPapers_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalSchema: "academics",
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamPapers_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamPapers_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "academics",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamPapers_ExamTerms_ExamTermId",
                        column: x => x.ExamTermId,
                        principalSchema: "exams",
                        principalTable: "ExamTerms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamPapers_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MarkSheets",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    ExamPaperId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    SubmittedByAccountId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecidedByAccountId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReturnRemarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkSheets", x => x.Id);
                    table.UniqueConstraint("AK_MarkSheets_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_MarkSheets_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MarkSheets_ExamPapers_ExamPaperId",
                        column: x => x.ExamPaperId,
                        principalSchema: "exams",
                        principalTable: "ExamPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MarkSheets_MarkSheetStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "MarkSheetStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MarkSheets_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "MarkSheetStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Draft" },
                    { 2, "Submitted" },
                    { 3, "ReturnedForCorrection" },
                    { 4, "Approved" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExamPapers_AssessmentId",
                schema: "exams",
                table: "ExamPapers",
                column: "AssessmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamPapers_CampusId",
                schema: "exams",
                table: "ExamPapers",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamPapers_CourseId",
                schema: "exams",
                table: "ExamPapers",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamPapers_ExamTermId",
                schema: "exams",
                table: "ExamPapers",
                column: "ExamTermId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamPapers_SchoolId_ExamTermId_CourseId",
                schema: "exams",
                table: "ExamPapers",
                columns: new[] { "SchoolId", "ExamTermId", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamPapers_TenantId_SchoolId",
                schema: "exams",
                table: "ExamPapers",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamTerms_CampusId",
                schema: "exams",
                table: "ExamTerms",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamTerms_GradingScaleId",
                schema: "exams",
                table: "ExamTerms",
                column: "GradingScaleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamTerms_SchoolId_CampusId_AcademicYear",
                schema: "exams",
                table: "ExamTerms",
                columns: new[] { "SchoolId", "CampusId", "AcademicYear" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamTerms_TenantId_SchoolId",
                schema: "exams",
                table: "ExamTerms",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheets_CampusId",
                schema: "exams",
                table: "MarkSheets",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheets_ExamPaperId",
                schema: "exams",
                table: "MarkSheets",
                column: "ExamPaperId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheets_Status",
                schema: "exams",
                table: "MarkSheets",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheets_TenantId_SchoolId",
                schema: "exams",
                table: "MarkSheets",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "exams"."ExamTerms" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "exams"."ExamTerms" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "exams"."ExamTerms"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "exams"."ExamTerms"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "exams"."ExamPapers" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "exams"."ExamPapers" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "exams"."ExamPapers"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "exams"."ExamPapers"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "exams"."MarkSheets" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "exams"."MarkSheets" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "exams"."MarkSheets"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "exams"."MarkSheets"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MarkSheets",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamPapers",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "MarkSheetStatuses",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "ExamTerms",
                schema: "exams");
        }
    }
}
