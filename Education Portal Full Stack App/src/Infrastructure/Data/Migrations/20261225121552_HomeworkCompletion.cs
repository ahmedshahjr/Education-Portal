using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class HomeworkCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Completion",
                schema: "lms",
                table: "AssignmentSubmissions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HomeworkCompletions",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkCompletions", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "HomeworkCompletions",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Completed" },
                    { 2, "Incomplete" },
                    { 3, "Missing" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmissions_Completion",
                schema: "lms",
                table: "AssignmentSubmissions",
                column: "Completion");

            migrationBuilder.AddForeignKey(
                name: "FK_AssignmentSubmissions_HomeworkCompletions_Completion",
                schema: "lms",
                table: "AssignmentSubmissions",
                column: "Completion",
                principalSchema: "lookups",
                principalTable: "HomeworkCompletions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssignmentSubmissions_HomeworkCompletions_Completion",
                schema: "lms",
                table: "AssignmentSubmissions");

            migrationBuilder.DropTable(
                name: "HomeworkCompletions",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_AssignmentSubmissions_Completion",
                schema: "lms",
                table: "AssignmentSubmissions");

            migrationBuilder.DropColumn(
                name: "Completion",
                schema: "lms",
                table: "AssignmentSubmissions");
        }
    }
}
