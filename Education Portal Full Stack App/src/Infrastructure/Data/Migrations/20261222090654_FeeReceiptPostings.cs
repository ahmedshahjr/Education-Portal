using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeeReceiptPostings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeeReceiptPostings",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    FeeReceiptId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_FeeReceiptPostings", x => x.Id);
                    table.UniqueConstraint("AK_FeeReceiptPostings_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeReceiptPostings_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptPostings_FeePostingStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "FeePostingStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptPostings_FeeReceipts_FeeReceiptId",
                        column: x => x.FeeReceiptId,
                        principalSchema: "fees",
                        principalTable: "FeeReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptPostings_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptPostings_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeReceiptPostings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_CampusId",
                schema: "fees",
                table: "FeeReceiptPostings",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_FeeReceiptId",
                schema: "fees",
                table: "FeeReceiptPostings",
                column: "FeeReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_JournalEntryId",
                schema: "fees",
                table: "FeeReceiptPostings",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_SchoolId_FeeReceiptId",
                schema: "fees",
                table: "FeeReceiptPostings",
                columns: new[] { "SchoolId", "FeeReceiptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_SchoolId_Status",
                schema: "fees",
                table: "FeeReceiptPostings",
                columns: new[] { "SchoolId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_Status",
                schema: "fees",
                table: "FeeReceiptPostings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptPostings_TenantId_SchoolId",
                schema: "fees",
                table: "FeeReceiptPostings",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeReceiptPostings" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeReceiptPostings" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeReceiptPostings"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeReceiptPostings"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeeReceiptPostings",
                schema: "fees");

            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeReceiptPostings";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeReceiptPostings";
                ALTER TABLE "fees"."FeeReceiptPostings" DISABLE ROW LEVEL SECURITY;
                """);
        }
    }
}
