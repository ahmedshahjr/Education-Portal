using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class BankPayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BankPayouts",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    PaidOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankPayouts", x => x.Id);
                    table.UniqueConstraint("AK_BankPayouts_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_BankPayouts_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankPayouts_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankPayouts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankPayouts_CampusId",
                schema: "accounting",
                table: "BankPayouts",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_BankPayouts_SchoolId_CampusId_PaidOn",
                schema: "accounting",
                table: "BankPayouts",
                columns: new[] { "SchoolId", "CampusId", "PaidOn" });

            migrationBuilder.CreateIndex(
                name: "IX_BankPayouts_SchoolId_Reference",
                schema: "accounting",
                table: "BankPayouts",
                columns: new[] { "SchoolId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankPayouts_TenantId_SchoolId",
                schema: "accounting",
                table: "BankPayouts",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "accounting"."BankPayouts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "accounting"."BankPayouts" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "accounting"."BankPayouts"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "accounting"."BankPayouts"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankPayouts",
                schema: "accounting");

            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "accounting"."BankPayouts";
                DROP POLICY IF EXISTS "TenantIsolation" ON "accounting"."BankPayouts";
                ALTER TABLE "accounting"."BankPayouts" DISABLE ROW LEVEL SECURITY;
                """);
        }
    }
}
