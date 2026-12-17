using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentImportBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentImportOutcomes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentImportOutcomes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StudentImportBatches",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    TotalRows = table.Column<int>(type: "integer", nullable: false),
                    ImportedCount = table.Column<int>(type: "integer", nullable: false),
                    ErrorCount = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<int>(type: "integer", nullable: false),
                    ErrorReport = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentImportBatches", x => x.Id);
                    table.UniqueConstraint("AK_StudentImportBatches_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StudentImportBatches_StudentImportOutcomes_Outcome",
                        column: x => x.Outcome,
                        principalSchema: "lookups",
                        principalTable: "StudentImportOutcomes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentImportBatches_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "StudentImportOutcomes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Imported" },
                    { 2, "Refused" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentImportBatches_Outcome",
                schema: "schools",
                table: "StudentImportBatches",
                column: "Outcome");

            migrationBuilder.CreateIndex(
                name: "IX_StudentImportBatches_SchoolId_CampusId_Created",
                schema: "schools",
                table: "StudentImportBatches",
                columns: new[] { "SchoolId", "CampusId", "Created" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentImportBatches_TenantId_SchoolId",
                schema: "schools",
                table: "StudentImportBatches",
                columns: new[] { "TenantId", "SchoolId" });

            // Row-level security of every tenant-owned table (ADR-026), copied from TenantRowLevelSecurity and PeriodDataLocks.
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StudentImportBatches" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StudentImportBatches" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StudentImportBatches"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StudentImportBatches"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentImportBatches",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "StudentImportOutcomes",
                schema: "lookups");
        }
    }
}
