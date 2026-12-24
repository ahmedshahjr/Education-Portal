using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentLeaveDecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DecidedAt",
                schema: "schools",
                table: "StudentLeaveRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DecidedByUserDetailsId",
                schema: "schools",
                table: "StudentLeaveRequests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DecisionRemarks",
                schema: "schools",
                table: "StudentLeaveRequests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentLeaveRequests_DecidedByUserDetailsId",
                schema: "schools",
                table: "StudentLeaveRequests",
                column: "DecidedByUserDetailsId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentLeaveRequests_UserDetails_DecidedByUserDetailsId",
                schema: "schools",
                table: "StudentLeaveRequests",
                column: "DecidedByUserDetailsId",
                principalSchema: "schools",
                principalTable: "UserDetails",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentLeaveRequests_UserDetails_DecidedByUserDetailsId",
                schema: "schools",
                table: "StudentLeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_StudentLeaveRequests_DecidedByUserDetailsId",
                schema: "schools",
                table: "StudentLeaveRequests");

            migrationBuilder.DropColumn(
                name: "DecidedAt",
                schema: "schools",
                table: "StudentLeaveRequests");

            migrationBuilder.DropColumn(
                name: "DecidedByUserDetailsId",
                schema: "schools",
                table: "StudentLeaveRequests");

            migrationBuilder.DropColumn(
                name: "DecisionRemarks",
                schema: "schools",
                table: "StudentLeaveRequests");
        }
    }
}
