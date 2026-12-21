using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeeReceiptReversals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeeReceiptReversals",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    FeeReceiptId = table.Column<int>(type: "integer", nullable: false),
                    FeeInvoiceId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeReceiptReversals", x => x.Id);
                    table.UniqueConstraint("AK_FeeReceiptReversals_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeReceiptReversals_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptReversals_FeeInvoices_FeeInvoiceId",
                        column: x => x.FeeInvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptReversals_FeeReceipts_FeeReceiptId",
                        column: x => x.FeeReceiptId,
                        principalSchema: "fees",
                        principalTable: "FeeReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceiptReversals_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeReceiptReversals_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptReversals_CampusId",
                schema: "fees",
                table: "FeeReceiptReversals",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptReversals_FeeInvoiceId",
                schema: "fees",
                table: "FeeReceiptReversals",
                column: "FeeInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptReversals_FeeReceiptId",
                schema: "fees",
                table: "FeeReceiptReversals",
                column: "FeeReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptReversals_SchoolId_FeeReceiptId",
                schema: "fees",
                table: "FeeReceiptReversals",
                columns: new[] { "SchoolId", "FeeReceiptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceiptReversals_TenantId_SchoolId",
                schema: "fees",
                table: "FeeReceiptReversals",
                columns: new[] { "TenantId", "SchoolId" });

            // Row-level security of every tenant-owned table (ADR-026), copied from TenantRowLevelSecurity and PeriodDataLocks.
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeReceiptReversals" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeReceiptReversals" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeReceiptReversals"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeReceiptReversals"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeeReceiptReversals",
                schema: "fees");
        }
    }
}
