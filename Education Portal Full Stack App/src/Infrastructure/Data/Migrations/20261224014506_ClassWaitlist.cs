using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ClassWaitlist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassWaitlistEntries",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    EnquiryId = table.Column<int>(type: "integer", nullable: false),
                    ClassOfferingId = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassWaitlistEntries", x => x.Id);
                    table.UniqueConstraint("AK_ClassWaitlistEntries_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_ClassWaitlistEntries_AdmissionEnquiries_EnquiryId",
                        column: x => x.EnquiryId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionEnquiries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassWaitlistEntries_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassWaitlistEntries_ClassOfferings_ClassOfferingId",
                        column: x => x.ClassOfferingId,
                        principalSchema: "schools",
                        principalTable: "ClassOfferings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassWaitlistEntries_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassWaitlistEntries_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassWaitlistEntries_CampusId",
                schema: "admissions",
                table: "ClassWaitlistEntries",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassWaitlistEntries_ClassOfferingId_Position",
                schema: "admissions",
                table: "ClassWaitlistEntries",
                columns: new[] { "ClassOfferingId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassWaitlistEntries_EnquiryId_ClassOfferingId",
                schema: "admissions",
                table: "ClassWaitlistEntries",
                columns: new[] { "EnquiryId", "ClassOfferingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassWaitlistEntries_SchoolId",
                schema: "admissions",
                table: "ClassWaitlistEntries",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassWaitlistEntries_TenantId_SchoolId",
                schema: "admissions",
                table: "ClassWaitlistEntries",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "admissions"."ClassWaitlistEntries" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "admissions"."ClassWaitlistEntries" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "admissions"."ClassWaitlistEntries"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "admissions"."ClassWaitlistEntries"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "admissions"."ClassWaitlistEntries";
                DROP POLICY IF EXISTS "TenantIsolation" ON "admissions"."ClassWaitlistEntries";
                ALTER TABLE "admissions"."ClassWaitlistEntries" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "ClassWaitlistEntries",
                schema: "admissions");
        }
    }
}
