using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PayrollRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PayrollRunStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollRunStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PayrollRuns",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    BillingMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    PreparedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollRuns", x => x.Id);
                    table.UniqueConstraint("AK_PayrollRuns_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_PayrollRuns_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollRuns_PayrollRunStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "PayrollRunStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollRuns_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PayrollRuns_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollLines",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    PayrollRunId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Basic = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LoanDeductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    NetPay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollLines", x => x.Id);
                    table.UniqueConstraint("AK_PayrollLines_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_PayrollLines_NetNotNegative", "\"NetPay\" >= 0");
                    table.ForeignKey(
                        name: "FK_PayrollLines_PayrollRuns_PayrollRunId",
                        column: x => x.PayrollRunId,
                        principalSchema: "schools",
                        principalTable: "PayrollRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PayrollLines_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PayrollLines_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollLines_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollLoanRecoveries",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    PayrollRunId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeLoanInstallmentId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollLoanRecoveries", x => x.Id);
                    table.UniqueConstraint("AK_PayrollLoanRecoveries_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_PayrollLoanRecoveries_AmountPositive", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_PayrollLoanRecoveries_EmployeeLoanInstallment_EmployeeLoanI~",
                        column: x => x.EmployeeLoanInstallmentId,
                        principalSchema: "schools",
                        principalTable: "EmployeeLoanInstallment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollLoanRecoveries_PayrollRuns_PayrollRunId",
                        column: x => x.PayrollRunId,
                        principalSchema: "schools",
                        principalTable: "PayrollRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PayrollLoanRecoveries_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PayrollLoanRecoveries_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollLoanRecoveries_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "PayrollRunStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Draft" },
                    { 2, "Approved" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLines_PayrollRunId_UserDetailsId",
                schema: "schools",
                table: "PayrollLines",
                columns: new[] { "PayrollRunId", "UserDetailsId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLines_SchoolId",
                schema: "schools",
                table: "PayrollLines",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLines_TenantId_SchoolId",
                schema: "schools",
                table: "PayrollLines",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLines_UserDetailsId",
                schema: "schools",
                table: "PayrollLines",
                column: "UserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLoanRecoveries_EmployeeLoanInstallmentId",
                schema: "schools",
                table: "PayrollLoanRecoveries",
                column: "EmployeeLoanInstallmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLoanRecoveries_PayrollRunId",
                schema: "schools",
                table: "PayrollLoanRecoveries",
                column: "PayrollRunId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLoanRecoveries_SchoolId",
                schema: "schools",
                table: "PayrollLoanRecoveries",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLoanRecoveries_TenantId_SchoolId",
                schema: "schools",
                table: "PayrollLoanRecoveries",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLoanRecoveries_UserDetailsId",
                schema: "schools",
                table: "PayrollLoanRecoveries",
                column: "UserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_CampusId_BillingMonth",
                schema: "schools",
                table: "PayrollRuns",
                columns: new[] { "CampusId", "BillingMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_SchoolId_Status",
                schema: "schools",
                table: "PayrollRuns",
                columns: new[] { "SchoolId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_Status",
                schema: "schools",
                table: "PayrollRuns",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_TenantId_SchoolId",
                schema: "schools",
                table: "PayrollRuns",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."PayrollRuns" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."PayrollRuns" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."PayrollRuns"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."PayrollRuns"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."PayrollLines" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."PayrollLines" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."PayrollLines"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."PayrollLines"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."PayrollLoanRecoveries" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."PayrollLoanRecoveries" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."PayrollLoanRecoveries"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."PayrollLoanRecoveries"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayrollLines",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "PayrollLoanRecoveries",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "PayrollRuns",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "PayrollRunStatuses",
                schema: "lookups");
        }
    }
}
