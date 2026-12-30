using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EmployeeLoanAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeLoanAdjustmentTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLoanAdjustmentTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeLoanAdjustment",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    LoanId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SettledOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLoanAdjustment", x => x.Id);
                    table.UniqueConstraint("AK_EmployeeLoanAdjustment_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_EmployeeLoanAdjustments_AmountPositive", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_EmployeeLoanAdjustment_EmployeeLoanAdjustmentTypes_Type",
                        column: x => x.Type,
                        principalSchema: "lookups",
                        principalTable: "EmployeeLoanAdjustmentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeLoanAdjustment_EmployeeLoans_LoanId",
                        column: x => x.LoanId,
                        principalSchema: "schools",
                        principalTable: "EmployeeLoans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeLoanAdjustment_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeLoanAdjustment_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EmployeeLoanAdjustmentTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "EarlySettlement" },
                    { 2, "FinalExitDeduction" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 94, "EmployeeLoanSettled" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanAdjustment_LoanId",
                schema: "schools",
                table: "EmployeeLoanAdjustment",
                column: "LoanId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanAdjustment_SchoolId",
                schema: "schools",
                table: "EmployeeLoanAdjustment",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanAdjustment_TenantId_SchoolId",
                schema: "schools",
                table: "EmployeeLoanAdjustment",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoanAdjustment_Type",
                schema: "schools",
                table: "EmployeeLoanAdjustment",
                column: "Type");

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."EmployeeLoanAdjustment" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."EmployeeLoanAdjustment" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."EmployeeLoanAdjustment"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."EmployeeLoanAdjustment"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeLoanAdjustment",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "EmployeeLoanAdjustmentTypes",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 94);
        }
    }
}
