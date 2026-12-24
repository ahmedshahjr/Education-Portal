using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SectionStudents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SectionStudents",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    SectionId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SectionStudents", x => x.Id);
                    table.UniqueConstraint("AK_SectionStudents_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_SectionStudents_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "academics",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SectionStudents_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SectionStudents_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SectionStudents_SchoolId_SectionId_StudentUserDetailsId",
                schema: "academics",
                table: "SectionStudents",
                columns: new[] { "SchoolId", "SectionId", "StudentUserDetailsId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SectionStudents_SectionId",
                schema: "academics",
                table: "SectionStudents",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_SectionStudents_StudentUserDetailsId",
                schema: "academics",
                table: "SectionStudents",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_SectionStudents_TenantId_SchoolId",
                schema: "academics",
                table: "SectionStudents",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."SectionStudents" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."SectionStudents" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."SectionStudents"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."SectionStudents"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "academics"."SectionStudents";
                DROP POLICY IF EXISTS "TenantIsolation" ON "academics"."SectionStudents";
                ALTER TABLE "academics"."SectionStudents" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "SectionStudents",
                schema: "academics");
        }
    }
}
