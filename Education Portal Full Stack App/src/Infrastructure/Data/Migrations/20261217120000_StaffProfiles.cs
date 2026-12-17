using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NonTeachingDepartments",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NonTeachingDepartments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShiftRosters",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftRosters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffContractTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffContractTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffTracks",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffTracks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffProfiles",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    UserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Track = table.Column<int>(type: "integer", nullable: false),
                    ContractType = table.Column<int>(type: "integer", nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    JoiningDate = table.Column<DateOnly>(type: "date", nullable: false),
                    HighestQualification = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    MaxWeeklyPeriods = table.Column<int>(type: "integer", nullable: true),
                    SubstituteEligible = table.Column<bool>(type: "boolean", nullable: true),
                    Department = table.Column<int>(type: "integer", nullable: true),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ShiftRoster = table.Column<int>(type: "integer", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffProfiles", x => x.Id);
                    table.UniqueConstraint("AK_StaffProfiles_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_NonTeachingDepartments_Department",
                        column: x => x.Department,
                        principalSchema: "lookups",
                        principalTable: "NonTeachingDepartments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_ShiftRosters_ShiftRoster",
                        column: x => x.ShiftRoster,
                        principalSchema: "lookups",
                        principalTable: "ShiftRosters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_StaffContractTypes_ContractType",
                        column: x => x.ContractType,
                        principalSchema: "lookups",
                        principalTable: "StaffContractTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_StaffTracks_Track",
                        column: x => x.Track,
                        principalSchema: "lookups",
                        principalTable: "StaffTracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_UserDetails_UserDetailsId",
                        column: x => x.UserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "NonTeachingDepartments",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Admin" },
                    { 2, "Accounts" },
                    { 3, "FrontDesk" },
                    { 4, "Library" },
                    { 5, "Lab" },
                    { 6, "It" },
                    { 7, "Transport" },
                    { 8, "Hostel" },
                    { 9, "Security" },
                    { 10, "Maintenance" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ShiftRosters",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Morning" },
                    { 2, "Afternoon" },
                    { 3, "Night" },
                    { 4, "Rotating" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "StaffContractTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Permanent" },
                    { 2, "Contractual" },
                    { 3, "Visiting" },
                    { 4, "Probationary" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "StaffTracks",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Teaching" },
                    { 2, "NonTeaching" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_CampusId",
                schema: "schools",
                table: "StaffProfiles",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_ContractType",
                schema: "schools",
                table: "StaffProfiles",
                column: "ContractType");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_Department",
                schema: "schools",
                table: "StaffProfiles",
                column: "Department");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_SchoolId_EmployeeCode",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "SchoolId", "EmployeeCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_SchoolId_UserDetailsId",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "SchoolId", "UserDetailsId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_ShiftRoster",
                schema: "schools",
                table: "StaffProfiles",
                column: "ShiftRoster");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_TenantId_SchoolId",
                schema: "schools",
                table: "StaffProfiles",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_Track",
                schema: "schools",
                table: "StaffProfiles",
                column: "Track");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_UserDetailsId",
                schema: "schools",
                table: "StaffProfiles",
                column: "UserDetailsId");

            // Tenant isolation at the database (ADR-026, SEC-AUTHZ-12): the row-level policy and the trigger that fills TenantId.
            migrationBuilder.Sql("""
                ALTER TABLE "schools"."StaffProfiles" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."StaffProfiles" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."StaffProfiles"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."StaffProfiles"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "schools"."StaffProfiles";
                DROP POLICY IF EXISTS "TenantIsolation" ON "schools"."StaffProfiles";
                ALTER TABLE "schools"."StaffProfiles" DISABLE ROW LEVEL SECURITY;
                """);

            migrationBuilder.DropTable(
                name: "StaffProfiles",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "NonTeachingDepartments",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "ShiftRosters",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "StaffContractTypes",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "StaffTracks",
                schema: "lookups");
        }
    }
}
