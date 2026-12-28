using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffShiftHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "CheckInTime",
                schema: "schools",
                table: "StaffAttendances",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "CheckOutTime",
                schema: "schools",
                table: "StaffAttendances",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StaffShiftHours",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Shift = table.Column<int>(type: "integer", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffShiftHours", x => x.Id);
                    table.UniqueConstraint("AK_StaffShiftHours_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffShiftHours_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffShiftHours_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffShiftHours_ShiftRosters_Shift",
                        column: x => x.Shift,
                        principalSchema: "lookups",
                        principalTable: "ShiftRosters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffShiftHours_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffShiftHours_CampusId",
                schema: "schools",
                table: "StaffShiftHours",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffShiftHours_SchoolId_CampusId_Shift",
                schema: "schools",
                table: "StaffShiftHours",
                columns: new[] { "SchoolId", "CampusId", "Shift" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffShiftHours_Shift",
                schema: "schools",
                table: "StaffShiftHours",
                column: "Shift");

            migrationBuilder.CreateIndex(
                name: "IX_StaffShiftHours_TenantId_SchoolId",
                schema: "schools",
                table: "StaffShiftHours",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffShiftHours" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffShiftHours" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffShiftHours"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffShiftHours"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffShiftHours";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffShiftHours";
                ALTER TABLE "schools"."StaffShiftHours" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffShiftHours",
                schema: "schools");

            migrationBuilder.DropColumn(
                name: "CheckInTime",
                schema: "schools",
                table: "StaffAttendances");

            migrationBuilder.DropColumn(
                name: "CheckOutTime",
                schema: "schools",
                table: "StaffAttendances");
        }
    }
}
