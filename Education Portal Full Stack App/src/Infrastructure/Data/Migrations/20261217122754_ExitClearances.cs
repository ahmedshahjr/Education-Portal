using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExitClearances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExitTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExitTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExitClearances",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StaffUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    ExitDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    LibraryClearedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LibraryRemarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    InventoryClearedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    InventoryRemarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LoansClearedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LoansRemarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExitClearances", x => x.Id);
                    table.UniqueConstraint("AK_ExitClearances_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_ExitClearances_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExitClearances_ExitTypes_Type",
                        column: x => x.Type,
                        principalSchema: "lookups",
                        principalTable: "ExitTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExitClearances_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExitClearances_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExitClearances_UserDetails_StaffUserDetailsId",
                        column: x => x.StaffUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ExitTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Resignation" },
                    { 2, "Termination" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExitClearances_CampusId",
                schema: "schools",
                table: "ExitClearances",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_ExitClearances_SchoolId_StaffUserDetailsId",
                schema: "schools",
                table: "ExitClearances",
                columns: new[] { "SchoolId", "StaffUserDetailsId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExitClearances_StaffUserDetailsId",
                schema: "schools",
                table: "ExitClearances",
                column: "StaffUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_ExitClearances_TenantId_SchoolId",
                schema: "schools",
                table: "ExitClearances",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExitClearances_Type",
                schema: "schools",
                table: "ExitClearances",
                column: "Type");

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."ExitClearances" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."ExitClearances" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."ExitClearances"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."ExitClearances"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."ExitClearances";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."ExitClearances";
                ALTER TABLE "schools"."ExitClearances" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "ExitClearances",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "ExitTypes",
                schema: "lookups");
        }
    }
}
