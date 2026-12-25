using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClubSeatCapacity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SeatCapacity",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: false,
                defaultValue: 30);  // Existing clubs get 30 seats; set each club's real capacity (EDP-62).
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SeatCapacity",
                schema: "academics",
                table: "Clubs");
        }
    }
}
