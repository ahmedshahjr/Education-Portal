using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClubSeatCapacityAndRosterVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing clubs get 30 seats, or their current member count when that is more, so no roster is over its capacity (EDP-62).
            migrationBuilder.AddColumn<int>(
                name: "SeatCapacity",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.Sql(
                """
                UPDATE academics."Clubs" AS c
                SET "SeatCapacity" = GREATEST(30, (SELECT COUNT(*) FROM academics."ClubMemberships" AS m WHERE m."ClubId" = c."Id"))
                """);

            migrationBuilder.AddColumn<int>(
                name: "RosterVersion",
                schema: "academics",
                table: "Clubs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RosterVersion",
                schema: "academics",
                table: "Clubs");

            migrationBuilder.DropColumn(
                name: "SeatCapacity",
                schema: "academics",
                table: "Clubs");
        }
    }
}
