using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeeInvoicing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeeInvoiceStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeInvoiceStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeeInvoices",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    BillingPeriod = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Gross = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Discount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Net = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFine = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Paid = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Balance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeInvoices", x => x.Id);
                    table.UniqueConstraint("AK_FeeInvoices_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeInvoices_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeInvoices_FeeInvoiceStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "FeeInvoiceStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeInvoices_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeInvoices_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeInvoices_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeeInstallments",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    InvoiceId = table.Column<int>(type: "integer", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeInstallments", x => x.Id);
                    table.UniqueConstraint("AK_FeeInstallments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeInstallments_FeeInvoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeInstallments_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeInstallments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeeInvoiceLine",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    InvoiceId = table.Column<int>(type: "integer", nullable: false),
                    FeeHeadId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Discount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Net = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFeePerDay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFeeCap = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFine = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeInvoiceLine", x => x.Id);
                    table.UniqueConstraint("AK_FeeInvoiceLine_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeInvoiceLine_FeeHeads_FeeHeadId",
                        column: x => x.FeeHeadId,
                        principalSchema: "fees",
                        principalTable: "FeeHeads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeInvoiceLine_FeeInvoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "fees",
                        principalTable: "FeeInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeInvoiceLine_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeInvoiceLine_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "FeeInvoiceStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Issued" },
                    { 2, "PartiallyPaid" },
                    { 3, "Paid" },
                    { 4, "Overdue" },
                    { 5, "Voided" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeInstallments_InvoiceId_Sequence",
                schema: "fees",
                table: "FeeInstallments",
                columns: new[] { "InvoiceId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeInstallments_SchoolId",
                schema: "fees",
                table: "FeeInstallments",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInstallments_TenantId_SchoolId",
                schema: "fees",
                table: "FeeInstallments",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoiceLine_FeeHeadId",
                schema: "fees",
                table: "FeeInvoiceLine",
                column: "FeeHeadId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoiceLine_InvoiceId",
                schema: "fees",
                table: "FeeInvoiceLine",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoiceLine_SchoolId",
                schema: "fees",
                table: "FeeInvoiceLine",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoiceLine_TenantId_SchoolId",
                schema: "fees",
                table: "FeeInvoiceLine",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_CampusId",
                schema: "fees",
                table: "FeeInvoices",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_SchoolId_CampusId_Status",
                schema: "fees",
                table: "FeeInvoices",
                columns: new[] { "SchoolId", "CampusId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_SchoolId_Number",
                schema: "fees",
                table: "FeeInvoices",
                columns: new[] { "SchoolId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_SchoolId_StudentUserDetailsId_AcademicYear_Bill~",
                schema: "fees",
                table: "FeeInvoices",
                columns: new[] { "SchoolId", "StudentUserDetailsId", "AcademicYear", "BillingPeriod" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_Status",
                schema: "fees",
                table: "FeeInvoices",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_StudentUserDetailsId",
                schema: "fees",
                table: "FeeInvoices",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeInvoices_TenantId_SchoolId",
                schema: "fees",
                table: "FeeInvoices",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeInvoices" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeInvoices" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeInvoices"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeInvoices"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeInvoiceLine" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeInvoiceLine" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeInvoiceLine"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeInvoiceLine"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeInstallments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeInstallments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeInstallments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeInstallments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeInstallments";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeInstallments";
                ALTER TABLE "fees"."FeeInstallments" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeInvoiceLine";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeInvoiceLine";
                ALTER TABLE "fees"."FeeInvoiceLine" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeInvoices";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeInvoices";
                ALTER TABLE "fees"."FeeInvoices" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "FeeInstallments",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeeInvoiceLine",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeeInvoices",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeeInvoiceStatuses",
                schema: "lookups");
        }
    }
}
