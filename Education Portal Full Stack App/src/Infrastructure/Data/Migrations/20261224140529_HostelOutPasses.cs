using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class HostelOutPasses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OutPassStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutPassStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HostelOutPasses",
                schema: "hostel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    GuardianUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    OutAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpectedReturnAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConsentRecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConsentRecordedByAccountId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    ReturnedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelOutPasses", x => x.Id);
                    table.UniqueConstraint("AK_HostelOutPasses_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_HostelOutPasses_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelOutPasses_OutPassStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "OutPassStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelOutPasses_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelOutPasses_UserDetails_GuardianUserDetailsId",
                        column: x => x.GuardianUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelOutPasses_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "OutPassStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Requested" },
                    { 2, "Authorized" },
                    { 3, "Returned" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelOutPasses_CampusId",
                schema: "hostel",
                table: "HostelOutPasses",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelOutPasses_GuardianUserDetailsId",
                schema: "hostel",
                table: "HostelOutPasses",
                column: "GuardianUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelOutPasses_SchoolId_CampusId_Status",
                schema: "hostel",
                table: "HostelOutPasses",
                columns: new[] { "SchoolId", "CampusId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HostelOutPasses_Status",
                schema: "hostel",
                table: "HostelOutPasses",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_HostelOutPasses_StudentUserDetailsId",
                schema: "hostel",
                table: "HostelOutPasses",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelOutPasses_TenantId_SchoolId",
                schema: "hostel",
                table: "HostelOutPasses",
                columns: new[] { "TenantId", "SchoolId" });
            // Row-level security of every tenant-owned table (ADR-026), copied from SyncBatchLogs.
            migrationBuilder.Sql("""
                ALTER TABLE "hostel"."HostelOutPasses" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "hostel"."HostelOutPasses" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "hostel"."HostelOutPasses"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "hostel"."HostelOutPasses"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HostelOutPasses",
                schema: "hostel");

            migrationBuilder.DropTable(
                name: "OutPassStatuses",
                schema: "lookups");
        }
    }
}
