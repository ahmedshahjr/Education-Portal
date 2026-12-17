using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffClearanceAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffClearanceAlerts",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StaffClearanceId = table.Column<int>(type: "integer", nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    QueuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffClearanceAlerts", x => x.Id);
                    table.UniqueConstraint("AK_StaffClearanceAlerts_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffClearanceAlerts_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffClearanceAlerts_StaffClearances_StaffClearanceId",
                        column: x => x.StaffClearanceId,
                        principalSchema: "schools",
                        principalTable: "StaffClearances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffClearanceAlerts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearanceAlerts_SchoolId",
                schema: "schools",
                table: "StaffClearanceAlerts",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearanceAlerts_StaffClearanceId_ExpiryDate",
                schema: "schools",
                table: "StaffClearanceAlerts",
                columns: new[] { "StaffClearanceId", "ExpiryDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearanceAlerts_TenantId_SchoolId",
                schema: "schools",
                table: "StaffClearanceAlerts",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffClearanceAlerts_Unsent",
                schema: "schools",
                table: "StaffClearanceAlerts",
                column: "QueuedAt",
                filter: "\"SentAt\" IS NULL");
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffClearanceAlerts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffClearanceAlerts" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffClearanceAlerts"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffClearanceAlerts"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffClearanceAlerts";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffClearanceAlerts";
                ALTER TABLE "schools"."StaffClearanceAlerts" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffClearanceAlerts",
                schema: "schools");
        }
    }
}
