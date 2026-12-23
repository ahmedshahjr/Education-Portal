using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PayrollRunDisbursement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DisbursedAt",
                schema: "schools",
                table: "PayrollRuns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DisbursedBy",
                schema: "schools",
                table: "PayrollRuns",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "PayrollRunStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[] { 3, "Disbursed" });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 81, "PayrollRunDisbursed" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "PayrollRunStatuses",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 81);

            migrationBuilder.DropColumn(
                name: "DisbursedAt",
                schema: "schools",
                table: "PayrollRuns");

            migrationBuilder.DropColumn(
                name: "DisbursedBy",
                schema: "schools",
                table: "PayrollRuns");
        }
    }
}
