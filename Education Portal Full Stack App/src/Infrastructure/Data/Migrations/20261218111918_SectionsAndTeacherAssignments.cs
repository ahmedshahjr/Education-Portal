using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SectionsAndTeacherAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {






            migrationBuilder.CreateTable(
                name: "Sections",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    ClassOfferingId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sections", x => x.Id);
                    table.UniqueConstraint("AK_Sections_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_Sections_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sections_ClassOfferings_ClassOfferingId",
                        column: x => x.ClassOfferingId,
                        principalSchema: "schools",
                        principalTable: "ClassOfferings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sections_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherSectionAssignments",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    SectionId = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_TeacherSectionAssignments", x => x.Id);
                    table.UniqueConstraint("AK_TeacherSectionAssignments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_TeacherSectionAssignments_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "academics",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeacherSectionAssignments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherSectionAssignments_UserDetails_TeacherUserDetailsId",
                        column: x => x.TeacherUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });



            migrationBuilder.CreateIndex(
                name: "IX_Sections_CampusId",
                schema: "academics",
                table: "Sections",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_ClassOfferingId",
                schema: "academics",
                table: "Sections",
                column: "ClassOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_SchoolId_ClassOfferingId_Name",
                schema: "academics",
                table: "Sections",
                columns: new[] { "SchoolId", "ClassOfferingId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sections_TenantId_SchoolId",
                schema: "academics",
                table: "Sections",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherSectionAssignments_SchoolId_SectionId_TeacherUserDet~",
                schema: "academics",
                table: "TeacherSectionAssignments",
                columns: new[] { "SchoolId", "SectionId", "TeacherUserDetailsId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherSectionAssignments_SectionId",
                schema: "academics",
                table: "TeacherSectionAssignments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherSectionAssignments_TeacherUserDetailsId",
                schema: "academics",
                table: "TeacherSectionAssignments",
                column: "TeacherUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherSectionAssignments_TenantId_SchoolId",
                schema: "academics",
                table: "TeacherSectionAssignments",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."Sections" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."Sections" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."Sections"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."Sections"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."TeacherSectionAssignments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."TeacherSectionAssignments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."TeacherSectionAssignments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."TeacherSectionAssignments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "academics"."TeacherSectionAssignments";
                DROP POLICY IF EXISTS "TenantIsolation" ON "academics"."TeacherSectionAssignments";
                ALTER TABLE "academics"."TeacherSectionAssignments" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "academics"."Sections";
                DROP POLICY IF EXISTS "TenantIsolation" ON "academics"."Sections";
                ALTER TABLE "academics"."Sections" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "TeacherSectionAssignments",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "Sections",
                schema: "academics");








        }
    }
}
