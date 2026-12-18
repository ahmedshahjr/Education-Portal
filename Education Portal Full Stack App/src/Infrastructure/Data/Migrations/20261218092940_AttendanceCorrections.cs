using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLocked",
                schema: "attendance",
                table: "AttendanceRegisters",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LockedAt",
                schema: "attendance",
                table: "AttendanceRegisters",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LockedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AttendanceCorrectionAudits",
                schema: "attendance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    RegisterId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    OldStatus = table.Column<int>(type: "integer", nullable: false),
                    NewStatus = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ChangedByUserDetailsId = table.Column<int>(type: "integer", nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceCorrectionAudits", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceCorrectionAudits_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionAudits_AttendanceRegisters_RegisterId",
                        column: x => x.RegisterId,
                        principalSchema: "attendance",
                        principalTable: "AttendanceRegisters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionAudits_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionAudits_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionAudits_UserDetails_ChangedByUserDetails~",
                        column: x => x.ChangedByUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionAudits_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_LockedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "LockedByUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_CampusId",
                schema: "attendance",
                table: "AttendanceCorrectionAudits",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_ChangedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceCorrectionAudits",
                column: "ChangedByUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_RegisterId",
                schema: "attendance",
                table: "AttendanceCorrectionAudits",
                column: "RegisterId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_SchoolId_RegisterId_ChangedAt",
                schema: "attendance",
                table: "AttendanceCorrectionAudits",
                columns: new[] { "SchoolId", "RegisterId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_StudentUserDetailsId",
                schema: "attendance",
                table: "AttendanceCorrectionAudits",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_TenantId_SchoolId",
                schema: "attendance",
                table: "AttendanceCorrectionAudits",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRegisters_UserDetails_LockedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "LockedByUserDetailsId",
                principalSchema: "schools",
                principalTable: "UserDetails",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                ALTER TABLE "attendance"."AttendanceCorrectionAudits" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "attendance"."AttendanceCorrectionAudits" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "attendance"."AttendanceCorrectionAudits"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "attendance"."AttendanceCorrectionAudits"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRegisters_UserDetails_LockedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropTable(
                name: "AttendanceCorrectionAudits",
                schema: "attendance");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRegisters_LockedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropColumn(
                name: "IsLocked",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropColumn(
                name: "LockedAt",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropColumn(
                name: "LockedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisters");
        }
    }
}
