using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class OutboxDeliveredVia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeliveredVia",
                schema: "communication",
                table: "OutboxMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "OutboxChannels",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 3, "WhatsApp" },
                    { 4, "Sms" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_DeliveredVia",
                schema: "communication",
                table: "OutboxMessages",
                column: "DeliveredVia");

            migrationBuilder.AddForeignKey(
                name: "FK_OutboxMessages_OutboxChannels_DeliveredVia",
                schema: "communication",
                table: "OutboxMessages",
                column: "DeliveredVia",
                principalSchema: "lookups",
                principalTable: "OutboxChannels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OutboxMessages_OutboxChannels_DeliveredVia",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_DeliveredVia",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "OutboxChannels",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "OutboxChannels",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DropColumn(
                name: "DeliveredVia",
                schema: "communication",
                table: "OutboxMessages");
        }
    }
}
