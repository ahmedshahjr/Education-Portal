using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceRegisterLockChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendanceRegisterLockChanges",
                schema: "attendance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    RegisterId = table.Column<int>(type: "integer", nullable: false),
                    Locked = table.Column<bool>(type: "boolean", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangedByUserDetailsId = table.Column<int>(type: "integer", nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRegisterLockChanges", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceRegisterLockChanges_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterLockChanges_AttendanceRegisters_RegisterId",
                        column: x => x.RegisterId,
                        principalSchema: "attendance",
                        principalTable: "AttendanceRegisters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterLockChanges_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterLockChanges_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterLockChanges_UserDetails_ChangedByUserDeta~",
                        column: x => x.ChangedByUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 79, "AttendanceRegisterLockChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterLockChanges_CampusId",
                schema: "attendance",
                table: "AttendanceRegisterLockChanges",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterLockChanges_ChangedByUserDetailsId",
                schema: "attendance",
                table: "AttendanceRegisterLockChanges",
                column: "ChangedByUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterLockChanges_RegisterId",
                schema: "attendance",
                table: "AttendanceRegisterLockChanges",
                column: "RegisterId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterLockChanges_SchoolId_RegisterId_ChangedAt",
                schema: "attendance",
                table: "AttendanceRegisterLockChanges",
                columns: new[] { "SchoolId", "RegisterId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterLockChanges_TenantId_SchoolId",
                schema: "attendance",
                table: "AttendanceRegisterLockChanges",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "attendance"."AttendanceRegisterLockChanges" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "attendance"."AttendanceRegisterLockChanges" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "attendance"."AttendanceRegisterLockChanges"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "attendance"."AttendanceRegisterLockChanges"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceRegisterLockChanges",
                schema: "attendance");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 79);
        }
    }
}
