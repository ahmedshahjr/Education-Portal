using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class HomeworkMultipleFiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssignmentSubmissionFiles_SchoolId_SubmissionId",
                schema: "lms",
                table: "AssignmentSubmissionFiles");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmissionFiles_SchoolId_SubmissionId",
                schema: "lms",
                table: "AssignmentSubmissionFiles",
                columns: new[] { "SchoolId", "SubmissionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssignmentSubmissionFiles_SchoolId_SubmissionId",
                schema: "lms",
                table: "AssignmentSubmissionFiles");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmissionFiles_SchoolId_SubmissionId",
                schema: "lms",
                table: "AssignmentSubmissionFiles",
                columns: new[] { "SchoolId", "SubmissionId" },
                unique: true);
        }
    }
}
