using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class LibraryFinesToFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FeeInvoiceId",
                schema: "schools",
                table: "LibraryLoans",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LibraryLoans_FeeInvoiceId",
                schema: "schools",
                table: "LibraryLoans",
                column: "FeeInvoiceId");

            migrationBuilder.AddForeignKey(
                name: "FK_LibraryLoans_FeeInvoices_FeeInvoiceId",
                schema: "schools",
                table: "LibraryLoans",
                column: "FeeInvoiceId",
                principalSchema: "fees",
                principalTable: "FeeInvoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LibraryLoans_FeeInvoices_FeeInvoiceId",
                schema: "schools",
                table: "LibraryLoans");

            migrationBuilder.DropIndex(
                name: "IX_LibraryLoans_FeeInvoiceId",
                schema: "schools",
                table: "LibraryLoans");

            migrationBuilder.DropColumn(
                name: "FeeInvoiceId",
                schema: "schools",
                table: "LibraryLoans");
        }
    }
}
