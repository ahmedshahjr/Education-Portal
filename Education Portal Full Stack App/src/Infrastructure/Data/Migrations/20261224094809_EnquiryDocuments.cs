using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnquiryDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnquiryDocuments",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    EnquiryId = table.Column<int>(type: "integer", nullable: false),
                    SchoolDocumentId = table.Column<int>(type: "integer", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnquiryDocuments", x => x.Id);
                    table.UniqueConstraint("AK_EnquiryDocuments_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_EnquiryDocuments_AdmissionEnquiries_EnquiryId",
                        column: x => x.EnquiryId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionEnquiries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EnquiryDocuments_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnquiryDocuments_SchoolDocuments_SchoolDocumentId",
                        column: x => x.SchoolDocumentId,
                        principalSchema: "admissions",
                        principalTable: "SchoolDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnquiryDocuments_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EnquiryDocuments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryDocuments_CampusId",
                schema: "admissions",
                table: "EnquiryDocuments",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryDocuments_EnquiryId_SchoolDocumentId",
                schema: "admissions",
                table: "EnquiryDocuments",
                columns: new[] { "EnquiryId", "SchoolDocumentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryDocuments_SchoolDocumentId",
                schema: "admissions",
                table: "EnquiryDocuments",
                column: "SchoolDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryDocuments_SchoolId",
                schema: "admissions",
                table: "EnquiryDocuments",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_EnquiryDocuments_TenantId_SchoolId",
                schema: "admissions",
                table: "EnquiryDocuments",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "admissions"."EnquiryDocuments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "admissions"."EnquiryDocuments" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "admissions"."EnquiryDocuments"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "admissions"."EnquiryDocuments"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "admissions"."EnquiryDocuments";
                DROP POLICY IF EXISTS "TenantIsolation" ON "admissions"."EnquiryDocuments";
                ALTER TABLE "admissions"."EnquiryDocuments" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "EnquiryDocuments",
                schema: "admissions");
        }
    }
}
