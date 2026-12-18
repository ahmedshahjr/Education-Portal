using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class LibraryCirculation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LibraryBooks",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    Isbn = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Author = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ShelfLocation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ReplacementCost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBooks", x => x.Id);
                    table.UniqueConstraint("AK_LibraryBooks_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_LibraryBooks_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryBooks_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LibraryBooks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryBorrowerTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBorrowerTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LibraryCopyStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryCopyStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LibraryBookCopies",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    LibraryBookId = table.Column<int>(type: "integer", nullable: false),
                    Barcode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    WriteOffReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBookCopies", x => x.Id);
                    table.UniqueConstraint("AK_LibraryBookCopies_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_LibraryBookCopies_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryBookCopies_LibraryBooks_LibraryBookId",
                        column: x => x.LibraryBookId,
                        principalSchema: "schools",
                        principalTable: "LibraryBooks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryBookCopies_LibraryCopyStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "LibraryCopyStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryBookCopies_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LibraryBookCopies_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryLoans",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    CampusId = table.Column<int>(type: "integer", nullable: false),
                    CopyId = table.Column<int>(type: "integer", nullable: false),
                    BorrowerUserDetailsId = table.Column<int>(type: "integer", nullable: false),
                    BorrowerType = table.Column<int>(type: "integer", nullable: false),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReturnDate = table.Column<DateOnly>(type: "date", nullable: true),
                    FineAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryLoans", x => x.Id);
                    table.UniqueConstraint("AK_LibraryLoans_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_LibraryLoans_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "schools",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryLoans_LibraryBookCopies_CopyId",
                        column: x => x.CopyId,
                        principalSchema: "schools",
                        principalTable: "LibraryBookCopies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryLoans_LibraryBorrowerTypes_BorrowerType",
                        column: x => x.BorrowerType,
                        principalSchema: "lookups",
                        principalTable: "LibraryBorrowerTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryLoans_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalSchema: "schools",
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LibraryLoans_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryLoans_UserDetails_BorrowerUserDetailsId",
                        column: x => x.BorrowerUserDetailsId,
                        principalSchema: "schools",
                        principalTable: "UserDetails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "LibraryBorrowerTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Student" },
                    { 2, "Staff" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "LibraryCopyStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Available" },
                    { 2, "Issued" },
                    { 3, "Lost" },
                    { 4, "Damaged" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 70, "LibraryChanged" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_CampusId_Barcode",
                schema: "schools",
                table: "LibraryBookCopies",
                columns: new[] { "CampusId", "Barcode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_LibraryBookId",
                schema: "schools",
                table: "LibraryBookCopies",
                column: "LibraryBookId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_SchoolId",
                schema: "schools",
                table: "LibraryBookCopies",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_Status",
                schema: "schools",
                table: "LibraryBookCopies",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_TenantId_SchoolId",
                schema: "schools",
                table: "LibraryBookCopies",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBooks_CampusId",
                schema: "schools",
                table: "LibraryBooks",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBooks_SchoolId",
                schema: "schools",
                table: "LibraryBooks",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBooks_TenantId_SchoolId",
                schema: "schools",
                table: "LibraryBooks",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_BorrowerType",
                schema: "schools",
                table: "LibraryLoans",
                column: "BorrowerType");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_BorrowerUserDetailsId",
                schema: "schools",
                table: "LibraryLoans",
                column: "BorrowerUserDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_CampusId",
                schema: "schools",
                table: "LibraryLoans",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_CopyId_ReturnDate",
                schema: "schools",
                table: "LibraryLoans",
                columns: new[] { "CopyId", "ReturnDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_SchoolId_BorrowerUserDetailsId_ReturnDate",
                schema: "schools",
                table: "LibraryLoans",
                columns: new[] { "SchoolId", "BorrowerUserDetailsId", "ReturnDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_TenantId_SchoolId",
                schema: "schools",
                table: "LibraryLoans",
                columns: new[] { "TenantId", "SchoolId" });

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."LibraryBooks" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."LibraryBooks" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."LibraryBooks"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."LibraryBooks"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."LibraryBookCopies" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."LibraryBookCopies" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."LibraryBookCopies"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."LibraryBookCopies"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "schools"."LibraryLoans" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "schools"."LibraryLoans" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "schools"."LibraryLoans"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "schools"."LibraryLoans"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LibraryLoans",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "LibraryBookCopies",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "LibraryBorrowerTypes",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "LibraryBooks",
                schema: "schools");

            migrationBuilder.DropTable(
                name: "LibraryCopyStatuses",
                schema: "lookups");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 70);
        }
    }
}
