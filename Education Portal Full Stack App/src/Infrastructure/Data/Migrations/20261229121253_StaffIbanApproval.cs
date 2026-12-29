using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffIbanApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RegionalStaffIdBlindIndex",
                schema: "schools",
                table: "StaffProfiles",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IbanChangeStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IbanChangeStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffIbanChanges",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StaffProfileId = table.Column<int>(type: "integer", nullable: false),
                    IbanEncrypted = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    IbanLast4 = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    IbanBlindIndex = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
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
                    table.PrimaryKey("PK_StaffIbanChanges", x => x.Id);
                    table.UniqueConstraint("AK_StaffIbanChanges_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffIbanChanges_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffIbanChanges_IbanChangeStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "IbanChangeStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffIbanChanges_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffIbanChanges_StaffProfiles_StaffProfileId",
                        column: x => x.StaffProfileId,
                        principalSchema: "schools",
                        principalTable: "StaffProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffIbanChanges_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "IbanChangeStatuses",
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
                values: new object[] { 92, "StaffIbanChangeDecided" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_SchoolId_RegionalStaffIdBlindIndex",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "SchoolId", "RegionalStaffIdBlindIndex" },
                unique: true,
                filter: "\"RegionalStaffIdBlindIndex\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffIbanChanges_CampusId",
                schema: "schools",
                table: "StaffIbanChanges",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffIbanChanges_SchoolId",
                schema: "schools",
                table: "StaffIbanChanges",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffIbanChanges_StaffProfileId",
                schema: "schools",
                table: "StaffIbanChanges",
                column: "StaffProfileId",
                unique: true,
                filter: "\"Status\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_StaffIbanChanges_Status",
                schema: "schools",
                table: "StaffIbanChanges",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_StaffIbanChanges_TenantId_SchoolId",
                schema: "schools",
                table: "StaffIbanChanges",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffIbanChanges" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffIbanChanges" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffIbanChanges"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffIbanChanges"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffIbanChanges";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffIbanChanges";
                ALTER TABLE "schools"."StaffIbanChanges" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffIbanChanges",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "IbanChangeStatuses",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_StaffProfiles_SchoolId_RegionalStaffIdBlindIndex",
                schema: "schools",
                table: "StaffProfiles");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 92);

            migrationBuilder.DropColumn(
                name: "RegionalStaffIdBlindIndex",
                schema: "schools",
                table: "StaffProfiles");
        }
    }
}
