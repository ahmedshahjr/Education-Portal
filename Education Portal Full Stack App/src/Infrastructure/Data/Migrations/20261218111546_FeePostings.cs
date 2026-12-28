using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeePostings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeePostingStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeePostingStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeePostings",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    FeeInvoiceId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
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
                    table.PrimaryKey("PK_FeePostings", x => x.Id);
                    table.UniqueConstraint("AK_FeePostings_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeePostings_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeePostings_FeeInvoices_FeeInvoiceId",
                        column: x => x.FeeInvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeePostings_FeePostingStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "FeePostingStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeePostings_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeePostings_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeePostings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "FeePostingStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Posted" },
                    { 3, "Failed" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_CampusId",
                schema: "fees",
                table: "FeePostings",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_FeeInvoiceId",
                schema: "fees",
                table: "FeePostings",
                column: "FeeInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_JournalEntryId",
                schema: "fees",
                table: "FeePostings",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_SchoolId_FeeInvoiceId",
                schema: "fees",
                table: "FeePostings",
                columns: new[] { "SchoolId", "FeeInvoiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_SchoolId_Status",
                schema: "fees",
                table: "FeePostings",
                columns: new[] { "SchoolId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_Status",
                schema: "fees",
                table: "FeePostings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FeePostings_TenantId_SchoolId",
                schema: "fees",
                table: "FeePostings",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeePostings" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeePostings" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeePostings"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeePostings"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeePostings";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeePostings";
                ALTER TABLE "fees"."FeePostings" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "FeePostings",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeePostingStatuses",
                schema: "lookups");

        }
    }
}
