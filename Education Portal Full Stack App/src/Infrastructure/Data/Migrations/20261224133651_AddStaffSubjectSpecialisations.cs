using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffSubjectSpecialisations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int[]>(
                name: "SubjectSpecialisations",
                schema: "schools",
                table: "StaffProfiles",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "'{}'::integer[]");

            migrationBuilder.CreateTable(
                name: "TeachingSubjects",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingSubjects", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "TeachingSubjects",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Mathematics" },
                    { 2, "English" },
                    { 3, "Urdu" },
                    { 4, "Arabic" },
                    { 5, "IslamicStudies" },
                    { 6, "Science" },
                    { 7, "Physics" },
                    { 8, "Chemistry" },
                    { 9, "Biology" },
                    { 10, "ComputerScience" },
                    { 11, "SocialStudies" },
                    { 12, "Geography" },
                    { 13, "History" },
                    { 14, "Art" },
                    { 15, "Music" },
                    { 16, "PhysicalEducation" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeachingSubjects",
                schema: "lookups");

            migrationBuilder.DropColumn(
                name: "SubjectSpecialisations",
                schema: "schools",
                table: "StaffProfiles");
        }
    }
}
