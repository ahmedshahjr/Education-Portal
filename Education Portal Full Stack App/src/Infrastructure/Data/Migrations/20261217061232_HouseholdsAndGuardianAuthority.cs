using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class HouseholdsAndGuardianAuthority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HouseholdId",
                schema: "schools",
                table: "StudentProfiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanCollectStudent",
                schema: "schools",
                table: "ParentStudents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasLegalCustody",
                schema: "schools",
                table: "ParentStudents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ReceivesAcademicNotices",
                schema: "schools",
                table: "ParentStudents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ReceivesFinancialNotices",
                schema: "schools",
                table: "ParentStudents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Households",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Households", x => x.Id);
                    table.UniqueConstraint("AK_Households_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_Households_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Households_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfiles_HouseholdId",
                schema: "schools",
                table: "StudentProfiles",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_Households_SchoolId_Code",
                schema: "schools",
                table: "Households",
                columns: new[] { "SchoolId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Households_TenantId_SchoolId",
                schema: "schools",
                table: "Households",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.AddForeignKey(
                name: "FK_StudentProfiles_Households_HouseholdId",
                schema: "schools",
                table: "StudentProfiles",
                column: "HouseholdId",
                principalSchema: "schools",
                principalTable: "Households",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."Households" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."Households" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."Households"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."Households"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentProfiles_Households_HouseholdId",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropTable(
                name: "Households",
                schema: "schools");

            migrationBuilder.DropIndex(
                name: "IX_StudentProfiles_HouseholdId",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "HouseholdId",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "CanCollectStudent",
                schema: "schools",
                table: "ParentStudents");

            migrationBuilder.DropColumn(
                name: "HasLegalCustody",
                schema: "schools",
                table: "ParentStudents");

            migrationBuilder.DropColumn(
                name: "ReceivesAcademicNotices",
                schema: "schools",
                table: "ParentStudents");

            migrationBuilder.DropColumn(
                name: "ReceivesFinancialNotices",
                schema: "schools",
                table: "ParentStudents");
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."Households";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."Households";
                ALTER TABLE "schools"."Households" DISABLE ROW LEVEL SECURITY;
                """);
        }
    }
}
