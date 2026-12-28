using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentBoardingEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BoardingKinds",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoardingKinds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StudentBoardingEvents",
                schema: "transport",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    RouteId = table.Column<int>(type: "integer", nullable: false),
                    AllocationId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentBoardingEvents", x => x.Id);
                    table.UniqueConstraint("AK_StudentBoardingEvents_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StudentBoardingEvents_BoardingKinds_Kind",
                        column: x => x.Kind,
                        principalSchema: "lookups",
                        principalTable: "BoardingKinds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentBoardingEvents_StudentTransportAllocations_Allocatio~",
                        column: x => x.AllocationId,
                        principalSchema: "transport",
                        principalTable: "StudentTransportAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentBoardingEvents_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentBoardingEvents_TransportRoutes_RouteId",
                        column: x => x.RouteId,
                        principalSchema: "transport",
                        principalTable: "TransportRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "BoardingKinds",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Boarded" },
                    { 2, "Dropped" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentBoardingEvents_AllocationId",
                schema: "transport",
                table: "StudentBoardingEvents",
                column: "AllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBoardingEvents_Kind",
                schema: "transport",
                table: "StudentBoardingEvents",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBoardingEvents_RouteId",
                schema: "transport",
                table: "StudentBoardingEvents",
                column: "RouteId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBoardingEvents_SchoolId_RouteId_RecordedAt",
                schema: "transport",
                table: "StudentBoardingEvents",
                columns: new[] { "SchoolId", "RouteId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentBoardingEvents_TenantId_SchoolId",
                schema: "transport",
                table: "StudentBoardingEvents",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "transport"."StudentBoardingEvents" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "transport"."StudentBoardingEvents" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "transport"."StudentBoardingEvents"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "transport"."StudentBoardingEvents"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "transport"."StudentBoardingEvents";
                DROP POLICY IF EXISTS "TenantIsolation" ON "transport"."StudentBoardingEvents";
                ALTER TABLE "transport"."StudentBoardingEvents" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "StudentBoardingEvents",
                schema: "transport");

            migrationBuilder.DropTable(
                name: "BoardingKinds",
                schema: "lookups");
        }
    }
}
