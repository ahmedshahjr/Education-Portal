using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelBedEndReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EndReason",
                schema: "hostel",
                table: "HostelBedAllocations",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HostelBedEndReasons",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelBedEndReasons", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "HostelBedEndReasons",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Transferred" },
                    { 2, "CheckedOut" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelBedAllocations_EndReason",
                schema: "hostel",
                table: "HostelBedAllocations",
                column: "EndReason");

            migrationBuilder.AddForeignKey(
                name: "FK_HostelBedAllocations_HostelBedEndReasons_EndReason",
                schema: "hostel",
                table: "HostelBedAllocations",
                column: "EndReason",
                principalSchema: "lookups",
                principalTable: "HostelBedEndReasons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HostelBedAllocations_HostelBedEndReasons_EndReason",
                schema: "hostel",
                table: "HostelBedAllocations");

            migrationBuilder.DropTable(
                name: "HostelBedEndReasons",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_HostelBedAllocations_EndReason",
                schema: "hostel",
                table: "HostelBedAllocations");

            migrationBuilder.DropColumn(
                name: "EndReason",
                schema: "hostel",
                table: "HostelBedAllocations");
        }
    }
}
