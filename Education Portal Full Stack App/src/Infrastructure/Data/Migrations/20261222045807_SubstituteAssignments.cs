using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SubstituteAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SubstitutionStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubstitutionStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubstituteAssignments",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    TimetableSlotId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    AbsentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    SubstituteUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CancelReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubstituteAssignments", x => x.Id);
                    table.UniqueConstraint("AK_SubstituteAssignments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_SubstitutionStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "SubstitutionStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_TimetableSlots_TimetableSlotId",
                        column: x => x.TimetableSlotId,
                        principalSchema: "academics",
                        principalTable: "TimetableSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_UserDetails_AbsentUserDetailsId",
                        column: x => x.AbsentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubstituteAssignments_UserDetails_SubstituteUserDetailsId",
                        column: x => x.SubstituteUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SubstitutionStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Uncovered" },
                    { 2, "Covered" },
                    { 3, "Cancelled" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_AbsentUserDetailsId",
                schema: "academics",
                table: "SubstituteAssignments",
                column: "AbsentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_CampusId_Date",
                schema: "academics",
                table: "SubstituteAssignments",
                columns: new[] { "CampusId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_SchoolId_SubstituteUserDetailsId_Date",
                schema: "academics",
                table: "SubstituteAssignments",
                columns: new[] { "SchoolId", "SubstituteUserDetailsId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_SchoolId_TimetableSlotId_Date",
                schema: "academics",
                table: "SubstituteAssignments",
                columns: new[] { "SchoolId", "TimetableSlotId", "Date" },
                unique: true,
                filter: "\"Status\" = 2");

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_Status",
                schema: "academics",
                table: "SubstituteAssignments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_SubstituteUserDetailsId",
                schema: "academics",
                table: "SubstituteAssignments",
                column: "SubstituteUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_TenantId_SchoolId",
                schema: "academics",
                table: "SubstituteAssignments",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubstituteAssignments_TimetableSlotId",
                schema: "academics",
                table: "SubstituteAssignments",
                column: "TimetableSlotId");

            migrationBuilder.Sql("""
                ALTER TABLE "academics"."SubstituteAssignments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."SubstituteAssignments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."SubstituteAssignments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."SubstituteAssignments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "academics"."SubstituteAssignments";
                DROP POLICY IF EXISTS "TenantIsolation" ON "academics"."SubstituteAssignments";
                ALTER TABLE "academics"."SubstituteAssignments" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "SubstituteAssignments",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "SubstitutionStatuses",
                schema: "lookups");
        }
    }
}
