using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeeConcessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "fees");

            migrationBuilder.CreateTable(
                name: "FeeConcessionKinds",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeConcessionKinds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeeConcessionStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeConcessionStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeeDiscountTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeDiscountTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeeConcessions",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DiscountType = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ProposedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    DecisionBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_FeeConcessions", x => x.Id);
                    table.UniqueConstraint("AK_FeeConcessions_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_FeeConcessionKinds_Kind",
                        column: x => x.Kind,
                        principalSchema: "lookups",
                        principalTable: "FeeConcessionKinds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_FeeConcessionStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "FeeConcessionStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_FeeDiscountTypes_DiscountType",
                        column: x => x.DiscountType,
                        principalSchema: "lookups",
                        principalTable: "FeeDiscountTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeConcessions_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "FeeConcessionKinds",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Sibling" },
                    { 2, "Merit" },
                    { 3, "Need" },
                    { 4, "StaffChild" },
                    { 5, "Waiver" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "FeeConcessionStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Approved" },
                    { 3, "Rejected" },
                    { 4, "Revoked" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "FeeDiscountTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Percent" },
                    { 2, "Amount" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_CampusId",
                schema: "fees",
                table: "FeeConcessions",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_DiscountType",
                schema: "fees",
                table: "FeeConcessions",
                column: "DiscountType");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_Kind",
                schema: "fees",
                table: "FeeConcessions",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_SchoolId_CampusId_Status",
                schema: "fees",
                table: "FeeConcessions",
                columns: new[] { "SchoolId", "CampusId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_SchoolId_StudentUserDetailsId",
                schema: "fees",
                table: "FeeConcessions",
                columns: new[] { "SchoolId", "StudentUserDetailsId" });

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_Status",
                schema: "fees",
                table: "FeeConcessions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_StudentUserDetailsId",
                schema: "fees",
                table: "FeeConcessions",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessions_TenantId_SchoolId",
                schema: "fees",
                table: "FeeConcessions",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeConcessions" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeConcessions" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeConcessions"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeConcessions"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "fees"."FeeConcessions";
                DROP POLICY IF EXISTS "TenantIsolation" ON "fees"."FeeConcessions";
                ALTER TABLE "fees"."FeeConcessions" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "FeeConcessions",
                schema: "fees");

            migrationBuilder.DropTable(
                name: "FeeConcessionKinds",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "FeeConcessionStatuses",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "FeeDiscountTypes",
                schema: "lookups");
        }
    }
}
