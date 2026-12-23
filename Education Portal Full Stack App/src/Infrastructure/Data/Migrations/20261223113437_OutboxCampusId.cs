using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class OutboxCampusId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CampusId",
                schema: "communication",
                table: "OutboxMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_CampusId",
                schema: "communication",
                table: "OutboxMessages",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_SchoolId_CampusId",
                schema: "communication",
                table: "OutboxMessages",
                columns: new[] { "SchoolId", "CampusId" });

            migrationBuilder.AddForeignKey(
                name: "FK_OutboxMessages_Campuses_CampusId",
                schema: "communication",
                table: "OutboxMessages",
                column: "CampusId",
                principalSchema: "schools",
                principalTable: "Campuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OutboxMessages_Campuses_CampusId",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_CampusId",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_SchoolId_CampusId",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "CampusId",
                schema: "communication",
                table: "OutboxMessages");
        }
    }
}
