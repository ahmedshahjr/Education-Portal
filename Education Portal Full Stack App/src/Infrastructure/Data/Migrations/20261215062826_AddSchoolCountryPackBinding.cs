using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSchoolCountryPackBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CountryPackCode",
                schema: "schools",
                table: "Schools",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CountryPackVersion",
                schema: "schools",
                table: "Schools",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CountryPackCode",
                schema: "schools",
                table: "Schools");

            migrationBuilder.DropColumn(
                name: "CountryPackVersion",
                schema: "schools",
                table: "Schools");
        }
    }
}
