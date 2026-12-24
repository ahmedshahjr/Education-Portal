using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReceiptSequences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Number",
                schema: "fees",
                table: "FeeReceipts",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateTable(
                name: "ReceiptSequences",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    PeriodKey = table.Column<int>(type: "integer", nullable: false),
                    LastNumber = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReceiptSequences", x => x.Id);
                    table.UniqueConstraint("AK_ReceiptSequences_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_ReceiptSequences_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReceiptSequences_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReceiptSequences_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptSequences_CampusId",
                schema: "fees",
                table: "ReceiptSequences",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptSequences_SchoolId_CampusId_PeriodKey",
                schema: "fees",
                table: "ReceiptSequences",
                columns: new[] { "SchoolId", "CampusId", "PeriodKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptSequences_TenantId_SchoolId",
                schema: "fees",
                table: "ReceiptSequences",
                columns: new[] { "TenantId", "SchoolId" });
            // Row-level security of every tenant-owned table (ADR-026), copied from SyncBatchIdempotency.
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."ReceiptSequences" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."ReceiptSequences" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."ReceiptSequences"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."ReceiptSequences"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            // The next receipt number of a campus in a month (EDP-69). One statement adds one to the count, so two payments
            // taken at once get different numbers. It runs as the caller, so row-level security still applies.
            migrationBuilder.Sql("""
                CREATE FUNCTION fees.next_receipt_sequence(p_school integer, p_campus integer, p_period integer)
                RETURNS integer
                LANGUAGE sql
                AS $$
                    INSERT INTO fees."ReceiptSequences" ("SchoolId", "CampusId", "PeriodKey", "LastNumber", "PublicId", "Created", "LastModified")
                    VALUES (p_school, p_campus, p_period, 1, gen_random_uuid(), now(), now())
                    ON CONFLICT ("SchoolId", "CampusId", "PeriodKey")
                    DO UPDATE SET "LastNumber" = fees."ReceiptSequences"."LastNumber" + 1, "LastModified" = now()
                    RETURNING "LastNumber";
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS fees.next_receipt_sequence(integer, integer, integer);");
            migrationBuilder.DropTable(
                name: "ReceiptSequences",
                schema: "fees");

            migrationBuilder.AlterColumn<string>(
                name: "Number",
                schema: "fees",
                table: "FeeReceipts",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(24)",
                oldMaxLength: 24);
        }
    }
}
