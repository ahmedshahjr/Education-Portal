using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PayrollStatutoryRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "StatutoryDeductions",
                schema: "schools",
                table: "PayrollLines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "CountryPackStatutoryRates",
                schema: "schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PackCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RatePercent = table.Column<decimal>(type: "numeric(6,4)", precision: 6, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CountryPackStatutoryRates", x => x.Id);
                    table.UniqueConstraint("AK_CountryPackStatutoryRates_PublicId", x => x.PublicId);
                    table.CheckConstraint("CK_CountryPackStatutoryRates_RatePercent", "\"RatePercent\" >= 0 AND \"RatePercent\" <= 100");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CountryPackStatutoryRates_PackCode_Code",
                schema: "schools",
                table: "CountryPackStatutoryRates",
                columns: new[] { "PackCode", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CountryPackStatutoryRates",
                schema: "schools");

            migrationBuilder.DropColumn(
                name: "StatutoryDeductions",
                schema: "schools",
                table: "PayrollLines");
        }
    }
}
