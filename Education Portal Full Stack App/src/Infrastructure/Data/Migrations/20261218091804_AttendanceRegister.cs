using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "attendance");

            migrationBuilder.CreateTable(
                name: "AttendanceAbsenceAlerts",
                schema: "attendance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    GuardianUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAbsenceAlerts", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceAbsenceAlerts_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AttendanceAbsenceAlerts_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAbsenceAlerts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAbsenceAlerts_UserDetails_GuardianUserDetailsId",
                        column: x => x.GuardianUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAbsenceAlerts_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRegisters",
                schema: "attendance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    MarkedByUserDetailsId = table.Column<int>(type: "integer", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRegisters", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceRegisters_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisters_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisters_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "academics",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisters_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisters_UserDetails_MarkedByUserDetailsId",
                        column: x => x.MarkedByUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceMarks",
                schema: "attendance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    RegisterId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceMarks", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceMarks_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AttendanceMarks_AttendanceRegisters_RegisterId",
                        column: x => x.RegisterId,
                        principalSchema: "attendance",
                        principalTable: "AttendanceRegisters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendanceMarks_AttendanceStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "AttendanceStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceMarks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceMarks_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "AttendanceStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Present" },
                    { 2, "Absent" },
                    { 3, "Late" },
                    { 4, "Excused" },
                    { 5, "HalfDay" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAbsenceAlerts_CampusId",
                schema: "attendance",
                table: "AttendanceAbsenceAlerts",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAbsenceAlerts_GuardianUserDetailsId",
                schema: "attendance",
                table: "AttendanceAbsenceAlerts",
                column: "GuardianUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAbsenceAlerts_SchoolId_StudentUserDetailsId_Guard~",
                schema: "attendance",
                table: "AttendanceAbsenceAlerts",
                columns: new[] { "SchoolId", "StudentUserDetailsId", "GuardianUserDetailsId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAbsenceAlerts_StudentUserDetailsId",
                schema: "attendance",
                table: "AttendanceAbsenceAlerts",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAbsenceAlerts_TenantId_SchoolId",
                schema: "attendance",
                table: "AttendanceAbsenceAlerts",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceMarks_RegisterId_StudentUserDetailsId",
                schema: "attendance",
                table: "AttendanceMarks",
                columns: new[] { "RegisterId", "StudentUserDetailsId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceMarks_Status",
                schema: "attendance",
                table: "AttendanceMarks",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceMarks_StudentUserDetailsId",
                schema: "attendance",
                table: "AttendanceMarks",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceMarks_TenantId_SchoolId",
                schema: "attendance",
                table: "AttendanceMarks",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_CampusId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_CourseId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_MarkedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "MarkedByUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_SchoolId_CourseId_Date",
                schema: "attendance",
                table: "AttendanceRegisters",
                columns: new[] { "SchoolId", "CourseId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_TenantId_SchoolId",
                schema: "attendance",
                table: "AttendanceRegisters",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "attendance"."AttendanceRegisters" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "attendance"."AttendanceRegisters" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "attendance"."AttendanceRegisters"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "attendance"."AttendanceRegisters"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "attendance"."AttendanceMarks" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "attendance"."AttendanceMarks" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "attendance"."AttendanceMarks"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "attendance"."AttendanceMarks"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "attendance"."AttendanceAbsenceAlerts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "attendance"."AttendanceAbsenceAlerts" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "attendance"."AttendanceAbsenceAlerts"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "attendance"."AttendanceAbsenceAlerts"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceAbsenceAlerts",
                schema: "attendance");

            migrationBuilder.DropTable(
                name: "AttendanceMarks",
                schema: "attendance");

            migrationBuilder.DropTable(
                name: "AttendanceRegisters",
                schema: "attendance");

            migrationBuilder.DropTable(
                name: "AttendanceStatuses",
                schema: "lookups");
        }
    }
}
