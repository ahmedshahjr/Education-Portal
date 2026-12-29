using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeeInvoiceTaxAndArrears : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                schema: "fees",
                table: "FeePostings",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "CountryPackCode",
                schema: "fees",
                table: "FeeInvoices",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CountryPackVersion",
                schema: "fees",
                table: "FeeInvoices",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PreviousArrears",
                schema: "fees",
                table: "FeeInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Tax",
                schema: "fees",
                table: "FeeInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRateSnapshot",
                schema: "fees",
                table: "FeeInvoices",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Tax",
                schema: "fees",
                table: "FeeInvoiceLine",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRate",
                schema: "fees",
                table: "FeeInvoiceLine",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FeeTaxRate",
                schema: "schools",
                table: "Countries",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TaxAmount",
                schema: "fees",
                table: "FeePostings");

            migrationBuilder.DropColumn(
                name: "CountryPackCode",
                schema: "fees",
                table: "FeeInvoices");

            migrationBuilder.DropColumn(
                name: "CountryPackVersion",
                schema: "fees",
                table: "FeeInvoices");

            migrationBuilder.DropColumn(
                name: "PreviousArrears",
                schema: "fees",
                table: "FeeInvoices");

            migrationBuilder.DropColumn(
                name: "Tax",
                schema: "fees",
                table: "FeeInvoices");

            migrationBuilder.DropColumn(
                name: "TaxRateSnapshot",
                schema: "fees",
                table: "FeeInvoices");

            migrationBuilder.DropColumn(
                name: "Tax",
                schema: "fees",
                table: "FeeInvoiceLine");

            migrationBuilder.DropColumn(
                name: "TaxRate",
                schema: "fees",
                table: "FeeInvoiceLine");

            migrationBuilder.DropColumn(
                name: "FeeTaxRate",
                schema: "schools",
                table: "Countries");
        }
    }
}
