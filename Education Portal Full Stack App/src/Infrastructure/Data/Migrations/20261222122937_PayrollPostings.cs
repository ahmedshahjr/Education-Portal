using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PayrollPostings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PayrollPostingStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollPostingStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PayrollPostings",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    PayrollRunId = table.Column<int>(type: "integer", nullable: false),
                    Gross = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Deductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Net = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LastError = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    JournalEntryId = table.Column<int>(type: "integer", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollPostings", x => x.Id);
                    table.UniqueConstraint("AK_PayrollPostings_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_PayrollPostings_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollPostings_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollPostings_PayrollPostingStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "PayrollPostingStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollPostings_PayrollRuns_PayrollRunId",
                        column: x => x.PayrollRunId,
                        principalSchema: "schools",
                        principalTable: "PayrollRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollPostings_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PayrollPostings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "PayrollPostingStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Posted" },
                    { 3, "Failed" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPostings_CampusId",
                schema: "schools",
                table: "PayrollPostings",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPostings_JournalEntryId",
                schema: "schools",
                table: "PayrollPostings",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPostings_PayrollRunId",
                schema: "schools",
                table: "PayrollPostings",
                column: "PayrollRunId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPostings_SchoolId_Status",
                schema: "schools",
                table: "PayrollPostings",
                columns: new[] { "SchoolId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPostings_Status",
                schema: "schools",
                table: "PayrollPostings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPostings_TenantId_SchoolId",
                schema: "schools",
                table: "PayrollPostings",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."PayrollPostings" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."PayrollPostings" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."PayrollPostings"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."PayrollPostings"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayrollPostings",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "PayrollPostingStatuses",
                schema: "lookups");
        }
    }
}
