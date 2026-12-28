using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SyncBatchLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SyncDirections",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncDirections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SyncBatchLogs",
                schema: "sync",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Direction = table.Column<int>(type: "integer", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Since = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OperationCount = table.Column<int>(type: "integer", nullable: false),
                    AppliedCount = table.Column<int>(type: "integer", nullable: false),
                    ConflictCount = table.Column<int>(type: "integer", nullable: false),
                    RejectedCount = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncBatchLogs", x => x.Id);
                    table.UniqueConstraint("AK_SyncBatchLogs_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_SyncBatchLogs_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncBatchLogs_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SyncBatchLogs_SyncDirections_Direction",
                        column: x => x.Direction,
                        principalSchema: "lookups",
                        principalTable: "SyncDirections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyncBatchLogs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SyncDirections",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Push" },
                    { 2, "Pull" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_SyncBatchLogs_CampusId",
                schema: "sync",
                table: "SyncBatchLogs",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_SyncBatchLogs_Direction",
                schema: "sync",
                table: "SyncBatchLogs",
                column: "Direction");

            migrationBuilder.CreateIndex(
                name: "IX_SyncBatchLogs_SchoolId_BatchId",
                schema: "sync",
                table: "SyncBatchLogs",
                columns: new[] { "SchoolId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_SyncBatchLogs_SchoolId_CampusId_Created",
                schema: "sync",
                table: "SyncBatchLogs",
                columns: new[] { "SchoolId", "CampusId", "Created" });

            migrationBuilder.CreateIndex(
                name: "IX_SyncBatchLogs_TenantId_SchoolId",
                schema: "sync",
                table: "SyncBatchLogs",
                columns: new[] { "TenantId", "SchoolId" });

            // Row-level security of every tenant-owned table (ADR-026), copied from ReceiptSequences.
            migrationBuilder.Sql("""
                ALTER TABLE "sync"."SyncBatchLogs" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "sync"."SyncBatchLogs" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "sync"."SyncBatchLogs"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "sync"."SyncBatchLogs"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SyncBatchLogs",
                schema: "sync");

            migrationBuilder.DropTable(
                name: "SyncDirections",
                schema: "lookups");
        }
    }
}
