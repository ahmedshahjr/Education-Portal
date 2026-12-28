using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelBedsAndWardens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HostelBedAllocations",
                schema: "hostel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    RoomId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelBedAllocations", x => x.Id);
                    table.UniqueConstraint("AK_HostelBedAllocations_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HostelBedAllocations_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBedAllocations_HostelRooms_RoomId",
                        column: x => x.RoomId,
                        principalSchema: "hostel",
                        principalTable: "HostelRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBedAllocations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBedAllocations_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelBuildingWardens",
                schema: "hostel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    BuildingId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelBuildingWardens", x => x.Id);
                    table.UniqueConstraint("AK_HostelBuildingWardens_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HostelBuildingWardens_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBuildingWardens_HostelBuildings_BuildingId",
                        column: x => x.BuildingId,
                        principalSchema: "hostel",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBuildingWardens_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBuildingWardens_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelBedAllocations_CampusId",
                schema: "hostel",
                table: "HostelBedAllocations",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBedAllocations_RoomId",
                schema: "hostel",
                table: "HostelBedAllocations",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBedAllocations_SchoolId_RoomId_EndedOn",
                schema: "hostel",
                table: "HostelBedAllocations",
                columns: new[] { "SchoolId", "RoomId", "EndedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_HostelBedAllocations_TenantId_SchoolId",
                schema: "hostel",
                table: "HostelBedAllocations",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "UX_HostelBedAllocations_OpenStudent",
                schema: "hostel",
                table: "HostelBedAllocations",
                column: "StudentUserDetailsId",
                unique: true,
                filter: "\"EndedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildingWardens_BuildingId",
                schema: "hostel",
                table: "HostelBuildingWardens",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildingWardens_CampusId",
                schema: "hostel",
                table: "HostelBuildingWardens",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildingWardens_SchoolId_BuildingId_UserDetailsId",
                schema: "hostel",
                table: "HostelBuildingWardens",
                columns: new[] { "SchoolId", "BuildingId", "UserDetailsId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildingWardens_TenantId_SchoolId",
                schema: "hostel",
                table: "HostelBuildingWardens",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildingWardens_UserDetailsId",
                schema: "hostel",
                table: "HostelBuildingWardens",
                column: "UserDetailsId");
            migrationBuilder.Sql("""
                ALTER TABLE "hostel"."HostelBedAllocations" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "hostel"."HostelBedAllocations" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "hostel"."HostelBedAllocations"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "hostel"."HostelBedAllocations"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                ALTER TABLE "hostel"."HostelBuildingWardens" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "hostel"."HostelBuildingWardens" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "hostel"."HostelBuildingWardens"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "hostel"."HostelBuildingWardens"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HostelBedAllocations",
                schema: "hostel");

            migrationBuilder.DropTable(
                name: "HostelBuildingWardens",
                schema: "hostel");
        }
    }
}
