using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InventoryAndAssetCustody : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InventoryStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InventoryUnits",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    SerialNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CurrentHolderUserDetailsId = table.Column<int>(type: "integer", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryUnits", x => x.Id);
                    table.UniqueConstraint("AK_InventoryUnits_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_InventoryUnits_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryUnits_InventoryStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "InventoryStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryUnits_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InventoryUnits_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryUnits_UserDetails_CurrentHolderUserDetailsId",
                        column: x => x.CurrentHolderUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssetCustodyLogs",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    InventoryUnitId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    IssuedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IssueCondition = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ReturnedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ReturnCondition = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetCustodyLogs", x => x.Id);
                    table.UniqueConstraint("AK_AssetCustodyLogs_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_AssetCustodyLogs_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetCustodyLogs_InventoryUnits_InventoryUnitId",
                        column: x => x.InventoryUnitId,
                        principalSchema: "schools",
                        principalTable: "InventoryUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetCustodyLogs_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssetCustodyLogs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetCustodyLogs_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "InventoryStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Available" },
                    { 2, "Issued" },
                    { 3, "Maintenance" },
                    { 4, "Retired" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ModuleCodes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 19, "Inventory" });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 68, "InventoryChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCustodyLogs_CampusId",
                schema: "schools",
                table: "AssetCustodyLogs",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetCustodyLogs_InventoryUnitId_ReturnedOn",
                schema: "schools",
                table: "AssetCustodyLogs",
                columns: new[] { "InventoryUnitId", "ReturnedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCustodyLogs_SchoolId_UserDetailsId_ReturnedOn",
                schema: "schools",
                table: "AssetCustodyLogs",
                columns: new[] { "SchoolId", "UserDetailsId", "ReturnedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCustodyLogs_TenantId_SchoolId",
                schema: "schools",
                table: "AssetCustodyLogs",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCustodyLogs_UserDetailsId",
                schema: "schools",
                table: "AssetCustodyLogs",
                column: "UserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryUnits_CampusId_SerialNumber",
                schema: "schools",
                table: "InventoryUnits",
                columns: new[] { "CampusId", "SerialNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryUnits_CurrentHolderUserDetailsId",
                schema: "schools",
                table: "InventoryUnits",
                column: "CurrentHolderUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryUnits_SchoolId",
                schema: "schools",
                table: "InventoryUnits",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryUnits_Status",
                schema: "schools",
                table: "InventoryUnits",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryUnits_TenantId_SchoolId",
                schema: "schools",
                table: "InventoryUnits",
                columns: new[] { "TenantId", "SchoolId" });


            migrationBuilder.Sql("""
                ALTER TABLE "schools"."InventoryUnits" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."InventoryUnits" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."InventoryUnits"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."InventoryUnits"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."AssetCustodyLogs" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."AssetCustodyLogs" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."AssetCustodyLogs"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."AssetCustodyLogs"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetCustodyLogs",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "InventoryUnits",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "InventoryStatuses",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "ModuleCodes",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 68);
        }
    }
}
