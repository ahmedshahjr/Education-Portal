using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffOnboardingAndPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BiometricPin",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Certifications",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StaffPhotos",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StaffProfileId = table.Column<int>(type: "integer", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false),
                    Version = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPhotos", x => x.Id);
                    table.UniqueConstraint("AK_StaffPhotos_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffPhotos_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffPhotos_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffPhotos_StaffProfiles_StaffProfileId",
                        column: x => x.StaffProfileId,
                        principalSchema: "schools",
                        principalTable: "StaffProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffPhotos_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_SchoolId_BiometricPin",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "SchoolId", "BiometricPin" },
                unique: true,
                filter: "\"BiometricPin\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPhotos_CampusId",
                schema: "schools",
                table: "StaffPhotos",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPhotos_SchoolId",
                schema: "schools",
                table: "StaffPhotos",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPhotos_StaffProfileId",
                schema: "schools",
                table: "StaffPhotos",
                column: "StaffProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffPhotos_TenantId_SchoolId",
                schema: "schools",
                table: "StaffPhotos",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffPhotos" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffPhotos" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffPhotos"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffPhotos"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffPhotos";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffPhotos";
                ALTER TABLE "schools"."StaffPhotos" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffPhotos",
                schema: "schools");

            migrationBuilder.DropIndex(
                name: "IX_StaffProfiles_SchoolId_BiometricPin",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "BiometricPin",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DropColumn(
                name: "Certifications",
                schema: "schools",
                table: "StaffProfiles");
        }
    }
}
