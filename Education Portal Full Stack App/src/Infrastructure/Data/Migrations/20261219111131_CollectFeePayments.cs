using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CollectFeePayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeeReceipts",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    FeeInvoiceId = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    ReceivedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CollectedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeReceipts", x => x.Id);
                    table.UniqueConstraint("AK_FeeReceipts_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeReceipts_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceipts_FeeInvoices_FeeInvoiceId",
                        column: x => x.FeeInvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceipts_PaymentMethods_Method",
                        column: x => x.Method,
                        principalSchema: "lookups",
                        principalTable: "PaymentMethods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeReceipts_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeReceipts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_CampusId",
                schema: "fees",
                table: "FeeReceipts",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_FeeInvoiceId",
                schema: "fees",
                table: "FeeReceipts",
                column: "FeeInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_Method",
                schema: "fees",
                table: "FeeReceipts",
                column: "Method");

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_SchoolId_FeeInvoiceId",
                schema: "fees",
                table: "FeeReceipts",
                columns: new[] { "SchoolId", "FeeInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_SchoolId_IdempotencyKey",
                schema: "fees",
                table: "FeeReceipts",
                columns: new[] { "SchoolId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_SchoolId_Number",
                schema: "fees",
                table: "FeeReceipts",
                columns: new[] { "SchoolId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeReceipts_TenantId_SchoolId",
                schema: "fees",
                table: "FeeReceipts",
                columns: new[] { "TenantId", "SchoolId" });

            // Row-level security of every tenant-owned table (ADR-026), copied from TenantRowLevelSecurity and PeriodDataLocks.
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeReceipts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeReceipts" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeReceipts"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeReceipts"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeeReceipts",
                schema: "fees");
        }
    }
}
