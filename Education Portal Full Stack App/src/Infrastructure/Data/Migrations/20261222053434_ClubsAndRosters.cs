using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ClubsAndRosters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AchievementCategories",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AchievementCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClubCategories",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClubCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Clubs",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    AdvisorUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    Schedule = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clubs", x => x.Id);
                    table.UniqueConstraint("AK_Clubs_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_Clubs_Capacity", "\"Capacity\" BETWEEN 1 AND 500");
                    table.ForeignKey(
                        name: "FK_Clubs_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Clubs_ClubCategories_Category",
                        column: x => x.Category,
                        principalSchema: "lookups",
                        principalTable: "ClubCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Clubs_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Clubs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Clubs_UserDetails_AdvisorUserDetailsId",
                        column: x => x.AdvisorUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClubMemberships",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    ClubId = table.Column<int>(type: "integer", nullable: false),
                    StudentProfileId = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClubMemberships", x => x.Id);
                    table.UniqueConstraint("AK_ClubMemberships_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_ClubMemberships_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClubMemberships_Clubs_ClubId",
                        column: x => x.ClubId,
                        principalSchema: "academics",
                        principalTable: "Clubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClubMemberships_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClubMemberships_StudentProfiles_StudentProfileId",
                        column: x => x.StudentProfileId,
                        principalSchema: "schools",
                        principalTable: "StudentProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClubMemberships_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentAchievements",
                schema: "academics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    StudentProfileId = table.Column<int>(type: "integer", nullable: false),
                    ClubId = table.Column<int>(type: "integer", nullable: true),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AchievedOn = table.Column<DateOnly>(type: "date", nullable: false),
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
                    table.PrimaryKey("PK_StudentAchievements", x => x.Id);
                    table.UniqueConstraint("AK_StudentAchievements_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_StudentAchievements_AchievementCategories_Category",
                        column: x => x.Category,
                        principalSchema: "lookups",
                        principalTable: "AchievementCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAchievements_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAchievements_Clubs_ClubId",
                        column: x => x.ClubId,
                        principalSchema: "academics",
                        principalTable: "Clubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAchievements_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudentAchievements_StudentProfiles_StudentProfileId",
                        column: x => x.StudentProfileId,
                        principalSchema: "schools",
                        principalTable: "StudentProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAchievements_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "AchievementCategories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Academic" },
                    { 2, "Sports" },
                    { 3, "Arts" },
                    { 4, "Leadership" },
                    { 5, "Community" },
                    { 6, "Other" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ClubCategories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Robotics" },
                    { 2, "Debate" },
                    { 3, "Sports" },
                    { 4, "Arts" },
                    { 5, "Other" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 72, "ClubChanged" },
                    { 73, "StudentAchievementRecorded" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClubMemberships_CampusId",
                schema: "academics",
                table: "ClubMemberships",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_ClubMemberships_ClubId_StudentProfileId",
                schema: "academics",
                table: "ClubMemberships",
                columns: new[] { "ClubId", "StudentProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClubMemberships_SchoolId",
                schema: "academics",
                table: "ClubMemberships",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_ClubMemberships_StudentProfileId",
                schema: "academics",
                table: "ClubMemberships",
                column: "StudentProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ClubMemberships_TenantId_SchoolId",
                schema: "academics",
                table: "ClubMemberships",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_AdvisorUserDetailsId",
                schema: "academics",
                table: "Clubs",
                column: "AdvisorUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_CampusId_Name",
                schema: "academics",
                table: "Clubs",
                columns: new[] { "CampusId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_Category",
                schema: "academics",
                table: "Clubs",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_SchoolId",
                schema: "academics",
                table: "Clubs",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_TenantId_SchoolId",
                schema: "academics",
                table: "Clubs",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_CampusId",
                schema: "academics",
                table: "StudentAchievements",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_Category",
                schema: "academics",
                table: "StudentAchievements",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_ClubId",
                schema: "academics",
                table: "StudentAchievements",
                column: "ClubId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_SchoolId",
                schema: "academics",
                table: "StudentAchievements",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_StudentProfileId",
                schema: "academics",
                table: "StudentAchievements",
                column: "StudentProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_TenantId_SchoolId",
                schema: "academics",
                table: "StudentAchievements",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "academics"."Clubs" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."Clubs" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."Clubs"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."Clubs"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "academics"."ClubMemberships" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."ClubMemberships" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."ClubMemberships"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."ClubMemberships"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "academics"."StudentAchievements" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "academics"."StudentAchievements" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "academics"."StudentAchievements"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "academics"."StudentAchievements"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClubMemberships",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "StudentAchievements",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "AchievementCategories",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "Clubs",
                schema: "academics");

            migrationBuilder.DropTable(
                name: "ClubCategories",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 72);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 73);
        }
    }
}
