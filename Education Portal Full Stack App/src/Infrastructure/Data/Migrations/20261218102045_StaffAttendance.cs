using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffAttendanceStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffAttendanceStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffAttendances",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Remarks = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffAttendances", x => x.Id);
                    table.UniqueConstraint("AK_StaffAttendances_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffAttendances_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffAttendances_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffAttendances_StaffAttendanceStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "StaffAttendanceStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffAttendances_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffAttendances_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "StaffAttendanceStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Present" },
                    { 2, "Absent" },
                    { 3, "Late" },
                    { 4, "HalfDay" },
                    { 5, "OnLeave" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendances_CampusId_Date",
                schema: "schools",
                table: "StaffAttendances",
                columns: new[] { "CampusId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendances_SchoolId_UserDetailsId_Date",
                schema: "schools",
                table: "StaffAttendances",
                columns: new[] { "SchoolId", "UserDetailsId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendances_Status",
                schema: "schools",
                table: "StaffAttendances",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendances_TenantId_SchoolId",
                schema: "schools",
                table: "StaffAttendances",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendances_UserDetailsId",
                schema: "schools",
                table: "StaffAttendances",
                column: "UserDetailsId");

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffAttendances" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffAttendances" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffAttendances"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffAttendances"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffAttendances";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffAttendances";
                ALTER TABLE "schools"."StaffAttendances" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffAttendances",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "StaffAttendanceStatuses",
                schema: "lookups");
        }
    }
}
