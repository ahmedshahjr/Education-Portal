using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchoolDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SchoolDocuments",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsCritical = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolDocuments", x => x.Id);
                    table.UniqueConstraint("AK_SchoolDocuments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_SchoolDocuments_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SchoolDocuments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolDocuments_SchoolId_Name",
                schema: "admissions",
                table: "SchoolDocuments",
                columns: new[] { "SchoolId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolDocuments_TenantId_SchoolId",
                schema: "admissions",
                table: "SchoolDocuments",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "admissions"."SchoolDocuments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "admissions"."SchoolDocuments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "admissions"."SchoolDocuments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "admissions"."SchoolDocuments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "admissions"."SchoolDocuments";
                DROP POLICY IF EXISTS "TenantIsolation" ON "admissions"."SchoolDocuments";
                ALTER TABLE "admissions"."SchoolDocuments" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "SchoolDocuments",
                schema: "admissions");
        }
    }
}
