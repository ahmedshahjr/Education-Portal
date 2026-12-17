using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffClearances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClearanceStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClearanceStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClearanceTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClearanceTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffClearances",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffClearances", x => x.Id);
                    table.UniqueConstraint("AK_StaffClearances_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffClearances_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffClearances_ClearanceStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "ClearanceStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffClearances_ClearanceTypes_Type",
                        column: x => x.Type,
                        principalSchema: "lookups",
                        principalTable: "ClearanceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffClearances_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffClearances_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffClearances_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ClearanceStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Verified" },
                    { 3, "Failed" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ClearanceTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "DrivingLicence" },
                    { 2, "PoliceClearance" },
                    { 3, "GoodConductCertificate" },
                    { 4, "TeachingPermit" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 67, "StaffClearanceChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearances_CampusId_ExpiryDate",
                schema: "schools",
                table: "StaffClearances",
                columns: new[] { "CampusId", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearances_SchoolId_UserDetailsId_Type",
                schema: "schools",
                table: "StaffClearances",
                columns: new[] { "SchoolId", "UserDetailsId", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearances_Status",
                schema: "schools",
                table: "StaffClearances",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearances_TenantId_SchoolId",
                schema: "schools",
                table: "StaffClearances",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearances_Type",
                schema: "schools",
                table: "StaffClearances",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearances_UserDetailsId",
                schema: "schools",
                table: "StaffClearances",
                column: "UserDetailsId");
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffClearances" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffClearances" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffClearances"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffClearances"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffClearances",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "ClearanceStatuses",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "ClearanceTypes",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 67);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffClearances";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffClearances";
                ALTER TABLE "schools"."StaffClearances" DISABLE ROW LEVEL SECURITY;
                """);
        }
    }
}
