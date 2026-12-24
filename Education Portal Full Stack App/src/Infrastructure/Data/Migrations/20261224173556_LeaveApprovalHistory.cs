using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class LeaveApprovalHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CancelledAt",
                schema: "schools",
                table: "LeaveApplications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledBy",
                schema: "schools",
                table: "LeaveApplications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DecidedAt",
                schema: "schools",
                table: "LeaveApplications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DecidedBy",
                schema: "schools",
                table: "LeaveApplications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UnpaidDays",
                schema: "schools",
                table: "LeaveApplications",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelledAt",
                schema: "schools",
                table: "LeaveApplications");

            migrationBuilder.DropColumn(
                name: "CancelledBy",
                schema: "schools",
                table: "LeaveApplications");

            migrationBuilder.DropColumn(
                name: "DecidedAt",
                schema: "schools",
                table: "LeaveApplications");

            migrationBuilder.DropColumn(
                name: "DecidedBy",
                schema: "schools",
                table: "LeaveApplications");

            migrationBuilder.DropColumn(
                name: "UnpaidDays",
                schema: "schools",
                table: "LeaveApplications");
        }
    }
}
