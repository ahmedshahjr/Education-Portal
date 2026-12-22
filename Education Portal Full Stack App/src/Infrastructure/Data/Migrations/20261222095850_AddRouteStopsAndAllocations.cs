using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRouteStopsAndAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VehicleId",
                schema: "transport",
                table: "TransportRoutes",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RouteStops",
                schema: "transport",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    RouteId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PickupTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouteStops", x => x.Id);
                    table.UniqueConstraint("AK_RouteStops_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_RouteStops_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RouteStops_TransportRoutes_RouteId",
                        column: x => x.RouteId,
                        principalSchema: "transport",
                        principalTable: "TransportRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentTransportAllocations",
                schema: "transport",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    RouteId = table.Column<int>(type: "integer", nullable: false),
                    RouteStopId = table.Column<int>(type: "integer", nullable: false),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentTransportAllocations", x => x.Id);
                    table.UniqueConstraint("AK_StudentTransportAllocations_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StudentTransportAllocations_RouteStops_RouteStopId",
                        column: x => x.RouteStopId,
                        principalSchema: "transport",
                        principalTable: "RouteStops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransportAllocations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransportAllocations_TransportRoutes_RouteId",
                        column: x => x.RouteId,
                        principalSchema: "transport",
                        principalTable: "TransportRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransportAllocations_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransportRoutes_VehicleId",
                schema: "transport",
                table: "TransportRoutes",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteStops_RouteId",
                schema: "transport",
                table: "RouteStops",
                column: "RouteId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteStops_SchoolId_RouteId_Sequence",
                schema: "transport",
                table: "RouteStops",
                columns: new[] { "SchoolId", "RouteId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RouteStops_TenantId_SchoolId",
                schema: "transport",
                table: "RouteStops",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransportAllocations_RouteId",
                schema: "transport",
                table: "StudentTransportAllocations",
                column: "RouteId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransportAllocations_RouteStopId",
                schema: "transport",
                table: "StudentTransportAllocations",
                column: "RouteStopId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransportAllocations_SchoolId_RouteId",
                schema: "transport",
                table: "StudentTransportAllocations",
                columns: new[] { "SchoolId", "RouteId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransportAllocations_SchoolId_StudentUserDetailsId",
                schema: "transport",
                table: "StudentTransportAllocations",
                columns: new[] { "SchoolId", "StudentUserDetailsId" },
                unique: true,
                filter: "\"EndedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransportAllocations_StudentUserDetailsId",
                schema: "transport",
                table: "StudentTransportAllocations",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransportAllocations_TenantId_SchoolId",
                schema: "transport",
                table: "StudentTransportAllocations",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.AddForeignKey(
                name: "FK_TransportRoutes_Vehicles_VehicleId",
                schema: "transport",
                table: "TransportRoutes",
                column: "VehicleId",
                principalSchema: "transport",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "transport"."RouteStops" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "transport"."RouteStops" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "transport"."RouteStops"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "transport"."RouteStops"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                ALTER TABLE "transport"."StudentTransportAllocations" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "transport"."StudentTransportAllocations" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "transport"."StudentTransportAllocations"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "transport"."StudentTransportAllocations"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TransportRoutes_Vehicles_VehicleId",
                schema: "transport",
                table: "TransportRoutes");

            migrationBuilder.DropTable(
                name: "StudentTransportAllocations",
                schema: "transport");

            migrationBuilder.DropTable(
                name: "RouteStops",
                schema: "transport");

            migrationBuilder.DropIndex(
                name: "IX_TransportRoutes_VehicleId",
                schema: "transport",
                table: "TransportRoutes");

            migrationBuilder.DropColumn(
                name: "VehicleId",
                schema: "transport",
                table: "TransportRoutes");
        }
    }
}
