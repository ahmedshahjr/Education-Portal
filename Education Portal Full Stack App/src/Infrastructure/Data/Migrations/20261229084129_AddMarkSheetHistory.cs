using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMarkSheetHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MarkSheetActions",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkSheetActions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarkSheetEvents",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    MarkSheetId = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkSheetEvents", x => x.Id);
                    table.UniqueConstraint("AK_MarkSheetEvents_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_MarkSheetEvents_MarkSheetActions_Action",
                        column: x => x.Action,
                        principalSchema: "lookups",
                        principalTable: "MarkSheetActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MarkSheetEvents_MarkSheets_MarkSheetId",
                        column: x => x.MarkSheetId,
                        principalSchema: "exams",
                        principalTable: "MarkSheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MarkSheetEvents_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "MarkSheetActions",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Submitted" },
                    { 2, "Approved" },
                    { 3, "Returned" },
                    { 4, "Reopened" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheetEvents_Action",
                schema: "exams",
                table: "MarkSheetEvents",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheetEvents_MarkSheetId",
                schema: "exams",
                table: "MarkSheetEvents",
                column: "MarkSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_MarkSheetEvents_TenantId_SchoolId",
                schema: "exams",
                table: "MarkSheetEvents",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "exams"."MarkSheetEvents" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "exams"."MarkSheetEvents" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "exams"."MarkSheetEvents"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "exams"."MarkSheetEvents"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MarkSheetEvents",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "MarkSheetActions",
                schema: "lookups");
        }
    }
}
