using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnquiryStatusTestAndReject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "lookups",
                table: "EnquiryStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 7, "TestScheduled" },
                    { 8, "Rejected" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "EnquiryStatuses",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "EnquiryStatuses",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
