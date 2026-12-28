using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffSalaryChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MonthlySalary",
                schema: "schools",
                table: "StaffProfiles",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SalaryChangeStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryChangeStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffSalaryChanges",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StaffProfileId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DecidedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffSalaryChanges", x => x.Id);
                    table.UniqueConstraint("AK_StaffSalaryChanges_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffSalaryChanges_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffSalaryChanges_SalaryChangeStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "SalaryChangeStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffSalaryChanges_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffSalaryChanges_StaffProfiles_StaffProfileId",
                        column: x => x.StaffProfileId,
                        principalSchema: "schools",
                        principalTable: "StaffProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffSalaryChanges_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SalaryChangeStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Approved" },
                    { 3, "Rejected" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 71, "StaffSalaryChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffSalaryChanges_CampusId",
                schema: "schools",
                table: "StaffSalaryChanges",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffSalaryChanges_SchoolId",
                schema: "schools",
                table: "StaffSalaryChanges",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffSalaryChanges_StaffProfileId_Status",
                schema: "schools",
                table: "StaffSalaryChanges",
                columns: new[] { "StaffProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffSalaryChanges_Status",
                schema: "schools",
                table: "StaffSalaryChanges",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_StaffSalaryChanges_TenantId_SchoolId",
                schema: "schools",
                table: "StaffSalaryChanges",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffSalaryChanges" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffSalaryChanges" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffSalaryChanges"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffSalaryChanges"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffSalaryChanges";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffSalaryChanges";
                ALTER TABLE "schools"."StaffSalaryChanges" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffSalaryChanges",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "SalaryChangeStatuses",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 71);

            migrationBuilder.DropColumn(
                name: "MonthlySalary",
                schema: "schools",
                table: "StaffProfiles");


        }
    }
}
