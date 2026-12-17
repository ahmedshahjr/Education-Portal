using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChartOfAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "accounting");

            migrationBuilder.CreateTable(
                name: "AccountTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LedgerAccounts",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    ParentId = table.Column<int>(type: "integer", nullable: true),
                    Tier = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    IsSystemControl = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerAccounts", x => x.Id);
                    table.UniqueConstraint("AK_LedgerAccounts_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_LedgerAccounts_Code", "\"Code\" ~ '^[0-9]{4,8}$'");
                    table.CheckConstraint("CK_LedgerAccounts_Tier", "\"Tier\" BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_LedgerAccounts_AccountTypes_Type",
                        column: x => x.Type,
                        principalSchema: "lookups",
                        principalTable: "AccountTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LedgerAccounts_LedgerAccounts_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "accounting",
                        principalTable: "LedgerAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LedgerAccounts_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LedgerAccounts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "AccountTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Asset" },
                    { 2, "Liability" },
                    { 3, "Equity" },
                    { 4, "Income" },
                    { 5, "Expense" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ModuleCodes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 19, "Accounting" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerAccounts_ParentId",
                schema: "accounting",
                table: "LedgerAccounts",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerAccounts_SchoolId_Code",
                schema: "accounting",
                table: "LedgerAccounts",
                columns: new[] { "SchoolId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerAccounts_TenantId_SchoolId",
                schema: "accounting",
                table: "LedgerAccounts",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerAccounts_Type",
                schema: "accounting",
                table: "LedgerAccounts",
                column: "Type");

            // ADR-026: row-level security and the TenantFromSchool trigger, as on every tenant-owned table.
            migrationBuilder.Sql("""
                ALTER TABLE "accounting"."LedgerAccounts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "accounting"."LedgerAccounts" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "accounting"."LedgerAccounts"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "accounting"."LedgerAccounts"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "accounting"."LedgerAccounts";
                DROP POLICY IF EXISTS "TenantIsolation" ON "accounting"."LedgerAccounts";
                ALTER TABLE "accounting"."LedgerAccounts" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "LedgerAccounts",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "AccountTypes",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "ModuleCodes",
                keyColumn: "Id",
                keyValue: 19);
        }
    }
}
