using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnrolmentPromotion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PreviousEnrolmentId",
                schema: "academics",
                table: "Enrolments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "academics",
                table: "Enrolments",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "EnrolmentStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrolmentStatuses", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EnrolmentStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Active" },
                    { 2, "Completed" },
                    { 3, "Graduated" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_PreviousEnrolmentId",
                schema: "academics",
                table: "Enrolments",
                column: "PreviousEnrolmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_Status",
                schema: "academics",
                table: "Enrolments",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrolments_EnrolmentStatuses_Status",
                schema: "academics",
                table: "Enrolments",
                column: "Status",
                principalSchema: "lookups",
                principalTable: "EnrolmentStatuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrolments_Enrolments_PreviousEnrolmentId",
                schema: "academics",
                table: "Enrolments",
                column: "PreviousEnrolmentId",
                principalSchema: "academics",
                principalTable: "Enrolments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Enrolments_EnrolmentStatuses_Status",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrolments_Enrolments_PreviousEnrolmentId",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.DropTable(
                name: "EnrolmentStatuses",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_Enrolments_PreviousEnrolmentId",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.DropIndex(
                name: "IX_Enrolments_Status",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.DropColumn(
                name: "PreviousEnrolmentId",
                schema: "academics",
                table: "Enrolments");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "academics",
                table: "Enrolments");
        }
    }
}
