using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InventoryPurchaseWarranty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PurchaseCost",
                schema: "schools",
                table: "InventoryUnits",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PurchasedOn",
                schema: "schools",
                table: "InventoryUnits",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "WarrantyExpiresOn",
                schema: "schools",
                table: "InventoryUnits",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PurchaseCost",
                schema: "schools",
                table: "InventoryUnits");

            migrationBuilder.DropColumn(
                name: "PurchasedOn",
                schema: "schools",
                table: "InventoryUnits");

            migrationBuilder.DropColumn(
                name: "WarrantyExpiresOn",
                schema: "schools",
                table: "InventoryUnits");
        }
    }
}
