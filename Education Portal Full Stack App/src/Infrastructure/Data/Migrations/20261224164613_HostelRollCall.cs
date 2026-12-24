using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class HostelRollCall : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HostelRollCallEntries",
                schema: "hostel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    RoomId = table.Column<int>(type: "integer", nullable: false),
                    AllocationId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    RollCallDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Present = table.Column<bool>(type: "boolean", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelRollCallEntries", x => x.Id);
                    table.UniqueConstraint("AK_HostelRollCallEntries_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HostelRollCallEntries_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelRollCallEntries_HostelBedAllocations_AllocationId",
                        column: x => x.AllocationId,
                        principalSchema: "hostel",
                        principalTable: "HostelBedAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelRollCallEntries_HostelRooms_RoomId",
                        column: x => x.RoomId,
                        principalSchema: "hostel",
                        principalTable: "HostelRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelRollCallEntries_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelRollCallEntries_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelRollCallEntries_AllocationId",
                schema: "hostel",
                table: "HostelRollCallEntries",
                column: "AllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRollCallEntries_CampusId",
                schema: "hostel",
                table: "HostelRollCallEntries",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRollCallEntries_RoomId",
                schema: "hostel",
                table: "HostelRollCallEntries",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRollCallEntries_SchoolId_AllocationId_RollCallDate",
                schema: "hostel",
                table: "HostelRollCallEntries",
                columns: new[] { "SchoolId", "AllocationId", "RollCallDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HostelRollCallEntries_StudentUserDetailsId",
                schema: "hostel",
                table: "HostelRollCallEntries",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRollCallEntries_TenantId_SchoolId",
                schema: "hostel",
                table: "HostelRollCallEntries",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "hostel"."HostelRollCallEntries" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "hostel"."HostelRollCallEntries" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "hostel"."HostelRollCallEntries"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "hostel"."HostelRollCallEntries"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "hostel"."HostelRollCallEntries";
                DROP POLICY IF EXISTS "TenantIsolation" ON "hostel"."HostelRollCallEntries";
                ALTER TABLE "hostel"."HostelRollCallEntries" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "HostelRollCallEntries",
                schema: "hostel");
        }
    }
}
