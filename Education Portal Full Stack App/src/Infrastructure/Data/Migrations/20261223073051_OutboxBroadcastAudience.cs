using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class OutboxBroadcastAudience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Audience",
                schema: "communication",
                table: "OutboxMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Audience",
                schema: "communication",
                table: "OutboxMessages",
                column: "Audience");

            migrationBuilder.AddForeignKey(
                name: "FK_OutboxMessages_EventAudiences_Audience",
                schema: "communication",
                table: "OutboxMessages",
                column: "Audience",
                principalSchema: "lookups",
                principalTable: "EventAudiences",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OutboxMessages_EventAudiences_Audience",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_Audience",
                schema: "communication",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "Audience",
                schema: "communication",
                table: "OutboxMessages");
        }
    }
}
