using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelBuildingsAndRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hostel");

            migrationBuilder.CreateTable(
                name: "HostelBuildings",
                schema: "hostel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GenderPolicy = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelBuildings", x => x.Id);
                    table.UniqueConstraint("AK_HostelBuildings_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HostelBuildings_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBuildings_SchoolGenderPolicies_GenderPolicy",
                        column: x => x.GenderPolicy,
                        principalSchema: "lookups",
                        principalTable: "SchoolGenderPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBuildings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelRooms",
                schema: "hostel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    BuildingId = table.Column<int>(type: "integer", nullable: false),
                    RoomNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BedCapacity = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelRooms", x => x.Id);
                    table.UniqueConstraint("AK_HostelRooms_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HostelRooms_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelRooms_HostelBuildings_BuildingId",
                        column: x => x.BuildingId,
                        principalSchema: "hostel",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelRooms_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildings_CampusId",
                schema: "hostel",
                table: "HostelBuildings",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildings_GenderPolicy",
                schema: "hostel",
                table: "HostelBuildings",
                column: "GenderPolicy");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildings_SchoolId_CampusId_Name",
                schema: "hostel",
                table: "HostelBuildings",
                columns: new[] { "SchoolId", "CampusId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildings_TenantId_SchoolId",
                schema: "hostel",
                table: "HostelBuildings",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_HostelRooms_BuildingId",
                schema: "hostel",
                table: "HostelRooms",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRooms_CampusId",
                schema: "hostel",
                table: "HostelRooms",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRooms_SchoolId_BuildingId_RoomNumber",
                schema: "hostel",
                table: "HostelRooms",
                columns: new[] { "SchoolId", "BuildingId", "RoomNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HostelRooms_TenantId_SchoolId",
                schema: "hostel",
                table: "HostelRooms",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "hostel"."HostelBuildings" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "hostel"."HostelBuildings" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "hostel"."HostelBuildings"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "hostel"."HostelBuildings"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                ALTER TABLE "hostel"."HostelRooms" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "hostel"."HostelRooms" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "hostel"."HostelRooms"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "hostel"."HostelRooms"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HostelRooms",
                schema: "hostel");

            migrationBuilder.DropTable(
                name: "HostelBuildings",
                schema: "hostel");
        }
    }
}
