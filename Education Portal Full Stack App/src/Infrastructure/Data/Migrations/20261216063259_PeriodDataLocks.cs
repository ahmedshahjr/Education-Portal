using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PeriodDataLocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DataLockSections",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataLockSections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PeriodLockChangeKinds",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodLockChangeKinds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PeriodLocks",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Section = table.Column<int>(type: "integer", nullable: false),
                    CutoffDate = table.Column<DateOnly>(type: "date", nullable: true),
                    UnlockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UnlockReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodLocks", x => x.Id);
                    table.UniqueConstraint("AK_PeriodLocks_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_PeriodLocks_DataLockSections_Section",
                        column: x => x.Section,
                        principalSchema: "lookups",
                        principalTable: "DataLockSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodLocks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PeriodLockChanges",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Section = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    PreviousCutoff = table.Column<DateOnly>(type: "date", nullable: true),
                    NewCutoff = table.Column<DateOnly>(type: "date", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActorId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodLockChanges", x => x.Id);
                    table.UniqueConstraint("AK_PeriodLockChanges_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_PeriodLockChanges_DataLockSections_Section",
                        column: x => x.Section,
                        principalSchema: "lookups",
                        principalTable: "DataLockSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodLockChanges_PeriodLockChangeKinds_Kind",
                        column: x => x.Kind,
                        principalSchema: "lookups",
                        principalTable: "PeriodLockChangeKinds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodLockChanges_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "DataLockSections",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "AdmissionsEnquiries" },
                    { 2, "AdmissionsDecisions" },
                    { 3, "StudentsJoining" },
                    { 4, "StudentsProfile" },
                    { 5, "StudentsEnrolments" },
                    { 6, "StudentsWithdrawals" },
                    { 7, "AttendanceStudentDaily" },
                    { 8, "AttendanceStudentLeaves" },
                    { 9, "ExamsMarkSheets" },
                    { 10, "ExamsPublishing" },
                    { 11, "ExamsPromotions" },
                    { 12, "FeesBilling" },
                    { 13, "FeesConcessions" },
                    { 14, "FeesCollection" },
                    { 15, "AccountingVouchers" },
                    { 16, "AccountingReconciliation" },
                    { 17, "HrStaffAttendanceAndLeaves" },
                    { 18, "HrPayrollRuns" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ModuleCodes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 18, "DataLocks" });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "PeriodLockChangeKinds",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "CutoffChanged" },
                    { 2, "TemporaryUnlockGranted" },
                    { 3, "ManuallyRelocked" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 66, "PeriodLockChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLockChanges_Kind",
                schema: "academics",
                table: "PeriodLockChanges",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLockChanges_SchoolId_CampusId_Section_At",
                schema: "academics",
                table: "PeriodLockChanges",
                columns: new[] { "SchoolId", "CampusId", "Section", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLockChanges_Section",
                schema: "academics",
                table: "PeriodLockChanges",
                column: "Section");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLockChanges_TenantId_SchoolId",
                schema: "academics",
                table: "PeriodLockChanges",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLocks_SchoolId_CampusId_Section",
                schema: "academics",
                table: "PeriodLocks",
                columns: new[] { "SchoolId", "CampusId", "Section" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLocks_Section",
                schema: "academics",
                table: "PeriodLocks",
                column: "Section");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodLocks_TenantId_SchoolId",
                schema: "academics",
                table: "PeriodLocks",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."PeriodLocks" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."PeriodLocks" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."PeriodLocks"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."PeriodLocks"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."PeriodLockChanges" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."PeriodLockChanges" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."PeriodLockChanges"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."PeriodLockChanges"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PeriodLockChanges",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "PeriodLocks",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "PeriodLockChangeKinds",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "DataLockSections",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "ModuleCodes",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 66);
        }
    }
}
