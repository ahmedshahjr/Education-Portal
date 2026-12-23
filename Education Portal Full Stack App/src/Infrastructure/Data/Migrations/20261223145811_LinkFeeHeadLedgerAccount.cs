using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkFeeHeadLedgerAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LedgerAccountId",
                schema: "fees",
                table: "FeeHeads",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeHeads_LedgerAccountId",
                schema: "fees",
                table: "FeeHeads",
                column: "LedgerAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_FeeHeads_LedgerAccounts_LedgerAccountId",
                schema: "fees",
                table: "FeeHeads",
                column: "LedgerAccountId",
                principalSchema: "accounting",
                principalTable: "LedgerAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FeeHeads_LedgerAccounts_LedgerAccountId",
                schema: "fees",
                table: "FeeHeads");

            migrationBuilder.DropIndex(
                name: "IX_FeeHeads_LedgerAccountId",
                schema: "fees",
                table: "FeeHeads");

            migrationBuilder.DropColumn(
                name: "LedgerAccountId",
                schema: "fees",
                table: "FeeHeads");
        }
    }
}
