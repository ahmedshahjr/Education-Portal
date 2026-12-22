using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EmployeeLoans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeLoanStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLoanStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeLoans",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Principal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InstallmentCount = table.Column<int>(type: "integer", nullable: false),
                    CurrencyDecimals = table.Column<int>(type: "integer", nullable: false),
                    StartRecoveryMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DecidedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLoans", x => x.Id);
                    table.UniqueConstraint("AK_EmployeeLoans_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_EmployeeLoans_InstallmentCount", "\"InstallmentCount\" BETWEEN 1 AND 120");
                    table.CheckConstraint("CK_EmployeeLoans_PrincipalPositive", "\"Principal\" > 0");
                    table.ForeignKey(
                        name: "FK_EmployeeLoans_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeLoans_EmployeeLoanStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "EmployeeLoanStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeLoans_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeLoans_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeLoans_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeLoanInstallment",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    LoanId = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    DueMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsRecovered = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLoanInstallment", x => x.Id);
                    table.UniqueConstraint("AK_EmployeeLoanInstallment_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_EmployeeLoanInstallments_AmountPositive", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_EmployeeLoanInstallment_EmployeeLoans_LoanId",
                        column: x => x.LoanId,
                        principalSchema: "schools",
                        principalTable: "EmployeeLoans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeLoanInstallment_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeLoanInstallment_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EmployeeLoanStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Active" },
                    { 3, "Rejected" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanInstallment_LoanId_Number",
                schema: "schools",
                table: "EmployeeLoanInstallment",
                columns: new[] { "LoanId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanInstallment_SchoolId_DueMonth_IsRecovered",
                schema: "schools",
                table: "EmployeeLoanInstallment",
                columns: new[] { "SchoolId", "DueMonth", "IsRecovered" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanInstallment_TenantId_SchoolId",
                schema: "schools",
                table: "EmployeeLoanInstallment",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoans_CampusId_Status",
                schema: "schools",
                table: "EmployeeLoans",
                columns: new[] { "CampusId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoans_OneOpenPerStaff",
                schema: "schools",
                table: "EmployeeLoans",
                column: "UserDetailsId",
                unique: true,
                filter: "\"Status\" IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoans_SchoolId_UserDetailsId_Status",
                schema: "schools",
                table: "EmployeeLoans",
                columns: new[] { "SchoolId", "UserDetailsId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoans_Status",
                schema: "schools",
                table: "EmployeeLoans",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoans_TenantId_SchoolId",
                schema: "schools",
                table: "EmployeeLoans",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."EmployeeLoans" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."EmployeeLoans" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."EmployeeLoans"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."EmployeeLoans"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."EmployeeLoanInstallment" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."EmployeeLoanInstallment" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."EmployeeLoanInstallment"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."EmployeeLoanInstallment"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."EmployeeLoans";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."EmployeeLoans";
                ALTER TABLE "schools"."EmployeeLoans" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."EmployeeLoanInstallment";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."EmployeeLoanInstallment";
                ALTER TABLE "schools"."EmployeeLoanInstallment" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "EmployeeLoanInstallment",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "EmployeeLoans",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "EmployeeLoanStatuses",
                schema: "lookups");
        }
    }
}
