using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClubCategorySeatsAndAdvisor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Category",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<int>(
                name: "FacultyAdvisorStaffProfileId",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "academics",
                table: "Clubs",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "RosterVersion",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Schedule",
                schema: "academics",
                table: "Clubs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SeatCapacity",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
            // Existing clubs get 30 seats, or their member count when that is more (EDP-62).
            migrationBuilder.Sql(
                "UPDATE academics.\"Clubs\" AS c SET \"SeatCapacity\" = GREATEST(30, (SELECT COUNT(*) FROM academics.\"ClubMemberships\" AS m WHERE m.\"ClubId\" = c.\"Id\"));");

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

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ClubCategories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Academic" },
                    { 2, "Sports" },
                    { 3, "Arts" },
                    { 4, "Service" },
                    { 5, "Technology" },
                    { 6, "Other" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_Category",
                schema: "academics",
                table: "Clubs",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Clubs_FacultyAdvisorStaffProfileId",
                schema: "academics",
                table: "Clubs",
                column: "FacultyAdvisorStaffProfileId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clubs_ClubCategories_Category",
                schema: "academics",
                table: "Clubs",
                column: "Category",
                principalSchema: "lookups",
                principalTable: "ClubCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Clubs_StaffProfiles_FacultyAdvisorStaffProfileId",
                schema: "academics",
                table: "Clubs",
                column: "FacultyAdvisorStaffProfileId",
                principalSchema: "schools",
                principalTable: "StaffProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clubs_ClubCategories_Category",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropForeignKey(
                name: "FK_Clubs_StaffProfiles_FacultyAdvisorStaffProfileId",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropTable(
                name: "ClubCategories",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_Clubs_Category",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropIndex(
                name: "IX_Clubs_FacultyAdvisorStaffProfileId",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "Category",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "FacultyAdvisorStaffProfileId",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "RosterVersion",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "Schedule",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "SeatCapacity",
                schema: "academics",
                table: "Clubs");
        }
    }
}
