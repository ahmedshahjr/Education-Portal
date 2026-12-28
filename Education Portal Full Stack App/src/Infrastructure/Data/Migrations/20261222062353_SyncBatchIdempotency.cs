using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SyncBatchIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sync");

            migrationBuilder.CreateTable(
                name: "DualPaymentConflicts",
                schema: "sync",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    FeeInvoiceId = table.Column<int>(type: "integer", nullable: false),
                    FeeReceiptId = table.Column<int>(type: "integer", nullable: false),
                    JournalEntryId = table.Column<int>(type: "integer", nullable: false),
                    ExcessAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DetectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DualPaymentConflicts", x => x.Id);
                    table.UniqueConstraint("AK_DualPaymentConflicts_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_DualPaymentConflicts_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DualPaymentConflicts_FeeInvoices_FeeInvoiceId",
                        column: x => x.FeeInvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DualPaymentConflicts_FeeReceipts_FeeReceiptId",
                        column: x => x.FeeReceiptId,
                        principalSchema: "fees",
                        principalTable: "FeeReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DualPaymentConflicts_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DualPaymentConflicts_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DualPaymentConflicts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SyncOutcomes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncOutcomes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SyncOperations",
                schema: "sync",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    ClientOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    FeeInvoiceId = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<int>(type: "integer", nullable: false),
                    AppliedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FeeReceiptId = table.Column<int>(type: "integer", nullable: true),
                    DualPaymentConflictId = table.Column<int>(type: "integer", nullable: true),
                    RejectionCode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncOperations", x => x.Id);
                    table.UniqueConstraint("AK_SyncOperations_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_SyncOperations_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncOperations_DualPaymentConflicts_DualPaymentConflictId",
                        column: x => x.DualPaymentConflictId,
                        principalSchema: "sync",
                        principalTable: "DualPaymentConflicts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncOperations_FeeInvoices_FeeInvoiceId",
                        column: x => x.FeeInvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncOperations_FeeReceipts_FeeReceiptId",
                        column: x => x.FeeReceiptId,
                        principalSchema: "fees",
                        principalTable: "FeeReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncOperations_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SyncOperations_SyncOutcomes_Outcome",
                        column: x => x.Outcome,
                        principalSchema: "lookups",
                        principalTable: "SyncOutcomes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncOperations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SyncOutcomes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Applied" },
                    { 2, "Conflict" },
                    { 3, "Rejected" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_CampusId",
                schema: "sync",
                table: "DualPaymentConflicts",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_FeeInvoiceId",
                schema: "sync",
                table: "DualPaymentConflicts",
                column: "FeeInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_FeeReceiptId",
                schema: "sync",
                table: "DualPaymentConflicts",
                column: "FeeReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_JournalEntryId",
                schema: "sync",
                table: "DualPaymentConflicts",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_SchoolId_FeeInvoiceId",
                schema: "sync",
                table: "DualPaymentConflicts",
                columns: new[] { "SchoolId", "FeeInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_SchoolId_FeeReceiptId",
                schema: "sync",
                table: "DualPaymentConflicts",
                columns: new[] { "SchoolId", "FeeReceiptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_TenantId_SchoolId",
                schema: "sync",
                table: "DualPaymentConflicts",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_CampusId",
                schema: "sync",
                table: "SyncOperations",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_DualPaymentConflictId",
                schema: "sync",
                table: "SyncOperations",
                column: "DualPaymentConflictId");

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_FeeInvoiceId",
                schema: "sync",
                table: "SyncOperations",
                column: "FeeInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_FeeReceiptId",
                schema: "sync",
                table: "SyncOperations",
                column: "FeeReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_Outcome",
                schema: "sync",
                table: "SyncOperations",
                column: "Outcome");

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_SchoolId_BatchId",
                schema: "sync",
                table: "SyncOperations",
                columns: new[] { "SchoolId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_SchoolId_CampusId_ClientOperationId",
                schema: "sync",
                table: "SyncOperations",
                columns: new[] { "SchoolId", "CampusId", "ClientOperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SyncOperations_TenantId_SchoolId",
                schema: "sync",
                table: "SyncOperations",
                columns: new[] { "TenantId", "SchoolId" });
            // Row-level security of every tenant-owned table (ADR-026), copied from TenantRowLevelSecurity and PeriodDataLocks.
            migrationBuilder.Sql("""
                ALTER TABLE "sync"."DualPaymentConflicts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "sync"."DualPaymentConflicts" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "sync"."DualPaymentConflicts"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "sync"."DualPaymentConflicts"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                ALTER TABLE "sync"."SyncOperations" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "sync"."SyncOperations" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "sync"."SyncOperations"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "sync"."SyncOperations"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SyncOperations",
                schema: "sync");

            migrationBuilder.DropTable(
                name: "DualPaymentConflicts",
                schema: "sync");

            migrationBuilder.DropTable(
                name: "SyncOutcomes",
                schema: "lookups");
        }
    }
}
