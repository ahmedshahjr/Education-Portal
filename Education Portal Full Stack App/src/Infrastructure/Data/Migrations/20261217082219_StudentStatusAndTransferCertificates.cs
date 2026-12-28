using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentStatusAndTransferCertificates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "schools",
                table: "StudentProfiles",
                type: "integer",
                nullable: false,
                defaultValue: 1);  // Active: every existing student starts Active

            migrationBuilder.CreateTable(
                name: "StudentStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TransferCertificates",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IssuedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferCertificates", x => x.Id);
                    table.UniqueConstraint("AK_TransferCertificates_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_TransferCertificates_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TransferCertificates_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferCertificates_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentStatusChanges",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    StudentUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    From = table.Column<int>(type: "integer", nullable: false),
                    To = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentStatusChanges", x => x.Id);
                    table.UniqueConstraint("AK_StudentStatusChanges_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_StudentStatuses_From",
                        column: x => x.From,
                        principalSchema: "lookups",
                        principalTable: "StudentStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_StudentStatuses_To",
                        column: x => x.To,
                        principalSchema: "lookups",
                        principalTable: "StudentStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_UserDetails_StudentUserDetailsId",
                        column: x => x.StudentUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "StudentStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Active" },
                    { 2, "Suspended" },
                    { 3, "Withdrawn" },
                    { 4, "TransferredOut" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfiles_Status",
                schema: "schools",
                table: "StudentProfiles",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_From",
                schema: "schools",
                table: "StudentStatusChanges",
                column: "From");

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_SchoolId_StudentUserDetailsId_Created",
                schema: "schools",
                table: "StudentStatusChanges",
                columns: new[] { "SchoolId", "StudentUserDetailsId", "Created" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_StudentUserDetailsId",
                schema: "schools",
                table: "StudentStatusChanges",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_TenantId_SchoolId",
                schema: "schools",
                table: "StudentStatusChanges",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_To",
                schema: "schools",
                table: "StudentStatusChanges",
                column: "To");

            migrationBuilder.CreateIndex(
                name: "IX_TransferCertificates_SchoolId_Number",
                schema: "schools",
                table: "TransferCertificates",
                columns: new[] { "SchoolId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferCertificates_StudentUserDetailsId",
                schema: "schools",
                table: "TransferCertificates",
                column: "StudentUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferCertificates_TenantId_SchoolId",
                schema: "schools",
                table: "TransferCertificates",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.AddForeignKey(
                name: "FK_StudentProfiles_StudentStatuses_Status",
                schema: "schools",
                table: "StudentProfiles",
                column: "Status",
                principalSchema: "lookups",
                principalTable: "StudentStatuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Row-level security of every tenant-owned table (ADR-026), copied from TenantRowLevelSecurity and PeriodDataLocks.
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StudentStatusChanges" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StudentStatusChanges" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StudentStatusChanges"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StudentStatusChanges"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            // Row-level security of every tenant-owned table (ADR-026), copied from TenantRowLevelSecurity and PeriodDataLocks.
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."TransferCertificates" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."TransferCertificates" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."TransferCertificates"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."TransferCertificates"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentProfiles_StudentStatuses_Status",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropTable(
                name: "StudentStatusChanges",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "TransferCertificates",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "StudentStatuses",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_StudentProfiles_Status",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "schools",
                table: "StudentProfiles");
        }
    }
}
