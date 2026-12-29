using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentGraduationAndProfileEdit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 91, "StudentProfileUpdated" });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "StudentStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[] { 5, "Graduated" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 91);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "StudentStatuses",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}
