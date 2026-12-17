using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeeHeadsAndSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "fees");

            migrationBuilder.CreateTable(
                name: "FeeTaxClassifications",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeTaxClassifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeeHeads",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TaxClassification = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeHeads", x => x.Id);
                    table.UniqueConstraint("AK_FeeHeads_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeHeads_FeeTaxClassifications_TaxClassification",
                        column: x => x.TaxClassification,
                        principalSchema: "lookups",
                        principalTable: "FeeTaxClassifications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeHeads_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeHeads_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeeSchedules",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    FeeHeadId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    DueDay = table.Column<int>(type: "integer", nullable: false),
                    LateFeePerDay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFeeCap = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SiblingDiscountPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeSchedules", x => x.Id);
                    table.UniqueConstraint("AK_FeeSchedules_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeSchedules_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeSchedules_FeeHeads_FeeHeadId",
                        column: x => x.FeeHeadId,
                        principalSchema: "fees",
                        principalTable: "FeeHeads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeSchedules_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeSchedules_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "FeeTaxClassifications",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "ZeroRated" },
                    { 2, "StandardRated" },
                    { 3, "Exempt" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeHeads_SchoolId_Code",
                schema: "fees",
                table: "FeeHeads",
                columns: new[] { "SchoolId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeHeads_TaxClassification",
                schema: "fees",
                table: "FeeHeads",
                column: "TaxClassification");

            migrationBuilder.CreateIndex(
                name: "IX_FeeHeads_TenantId_SchoolId",
                schema: "fees",
                table: "FeeHeads",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeSchedules_CampusId",
                schema: "fees",
                table: "FeeSchedules",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeSchedules_FeeHeadId",
                schema: "fees",
                table: "FeeSchedules",
                column: "FeeHeadId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeSchedules_SchoolId_CampusId_AcademicYear_Level_FeeHeadId",
                schema: "fees",
                table: "FeeSchedules",
                columns: new[] { "SchoolId", "CampusId", "AcademicYear", "Level", "FeeHeadId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeSchedules_TenantId_SchoolId",
                schema: "fees",
                table: "FeeSchedules",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeHeads" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeHeads" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeHeads"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeHeads"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeSchedules" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeSchedules" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeSchedules"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeSchedules"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeSchedules";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeSchedules";
                ALTER TABLE "fees"."FeeSchedules" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeHeads";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeHeads";
                ALTER TABLE "fees"."FeeHeads" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "FeeSchedules",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeeHeads",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeeTaxClassifications",
                schema: "lookups");
        }
    }
}
