using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotificationsFromOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "SchoolEventId",
                schema: "communication",
                table: "Notifications",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "SourceKey",
                schema: "communication",
                table: "Notifications",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "OutboxChannels",
                columns: new[] { "Id", "Name" },
                values: new object[] { 2, "InApp" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_SchoolId_RecipientAccountId_SourceKey",
                schema: "communication",
                table: "Notifications",
                columns: new[] { "SchoolId", "RecipientAccountId", "SourceKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_SchoolId_RecipientAccountId_SourceKey",
                schema: "communication",
                table: "Notifications");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "OutboxChannels",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DropColumn(
                name: "SourceKey",
                schema: "communication",
                table: "Notifications");

            migrationBuilder.AlterColumn<int>(
                name: "SchoolEventId",
                schema: "communication",
                table: "Notifications",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
