using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConcessionFeeHeads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeeConcessionFeeHeads",
                schema: "fees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    FeeConcessionId = table.Column<int>(type: "integer", nullable: false),
                    FeeHeadId = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeConcessionFeeHeads", x => x.Id);
                    table.UniqueConstraint("AK_FeeConcessionFeeHeads_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_FeeConcessionFeeHeads_FeeConcessions_FeeConcessionId",
                        column: x => x.FeeConcessionId,
                        principalSchema: "fees",
                        principalTable: "FeeConcessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeConcessionFeeHeads_FeeHeads_FeeHeadId",
                        column: x => x.FeeHeadId,
                        principalSchema: "fees",
                        principalTable: "FeeHeads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeeConcessionFeeHeads_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeeConcessionFeeHeads_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessionFeeHeads_FeeConcessionId_FeeHeadId",
                schema: "fees",
                table: "FeeConcessionFeeHeads",
                columns: new[] { "FeeConcessionId", "FeeHeadId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessionFeeHeads_FeeHeadId",
                schema: "fees",
                table: "FeeConcessionFeeHeads",
                column: "FeeHeadId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessionFeeHeads_SchoolId",
                schema: "fees",
                table: "FeeConcessionFeeHeads",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcessionFeeHeads_TenantId_SchoolId",
                schema: "fees",
                table: "FeeConcessionFeeHeads",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "fees"."FeeConcessionFeeHeads" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "fees"."FeeConcessionFeeHeads" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "fees"."FeeConcessionFeeHeads"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "fees"."FeeConcessionFeeHeads"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeeConcessionFeeHeads",
                schema: "fees");
        }
    }
}
