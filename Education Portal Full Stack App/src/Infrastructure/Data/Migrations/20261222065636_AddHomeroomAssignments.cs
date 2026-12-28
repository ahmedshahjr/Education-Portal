using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeroomAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HomeroomAssignments",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    ClassOfferingId = table.Column<int>(type: "integer", nullable: false),
                    Section = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    TeacherUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeroomAssignments", x => x.Id);
                    table.UniqueConstraint("AK_HomeroomAssignments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HomeroomAssignments_ClassOfferings_ClassOfferingId",
                        column: x => x.ClassOfferingId,
                        principalSchema: "schools",
                        principalTable: "ClassOfferings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeroomAssignments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeroomAssignments_UserDetails_TeacherUserDetailsId",
                        column: x => x.TeacherUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HomeroomAssignments_ClassOfferingId",
                schema: "academics",
                table: "HomeroomAssignments",
                column: "ClassOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_HomeroomAssignments_SchoolId_CampusId_ClassOfferingId_Secti~",
                schema: "academics",
                table: "HomeroomAssignments",
                columns: new[] { "SchoolId", "CampusId", "ClassOfferingId", "Section" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HomeroomAssignments_TeacherUserDetailsId",
                schema: "academics",
                table: "HomeroomAssignments",
                column: "TeacherUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_HomeroomAssignments_TenantId_SchoolId",
                schema: "academics",
                table: "HomeroomAssignments",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."HomeroomAssignments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."HomeroomAssignments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."HomeroomAssignments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."HomeroomAssignments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HomeroomAssignments",
                schema: "academics");
        }
    }
}
