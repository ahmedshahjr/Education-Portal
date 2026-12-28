using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ResolveSyncConflict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Resolution",
                schema: "sync",
                table: "DualPaymentConflicts",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionReason",
                schema: "sync",
                table: "DualPaymentConflicts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ResolvedAt",
                schema: "sync",
                table: "DualPaymentConflicts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConflictResolutions",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConflictResolutions", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ConflictResolutions",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "KeepCloudVersion" },
                    { 2, "KeepCampusVersion" },
                    { 3, "MarkResolved" }
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 81, "SyncConflictResolved" });

            migrationBuilder.CreateIndex(
                name: "IX_DualPaymentConflicts_Resolution",
                schema: "sync",
                table: "DualPaymentConflicts",
                column: "Resolution");

            migrationBuilder.AddForeignKey(
                name: "FK_DualPaymentConflicts_ConflictResolutions_Resolution",
                schema: "sync",
                table: "DualPaymentConflicts",
                column: "Resolution",
                principalSchema: "lookups",
                principalTable: "ConflictResolutions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DualPaymentConflicts_ConflictResolutions_Resolution",
                schema: "sync",
                table: "DualPaymentConflicts");

            migrationBuilder.DropTable(
                name: "ConflictResolutions",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_DualPaymentConflicts_Resolution",
                schema: "sync",
                table: "DualPaymentConflicts");

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 81);

            migrationBuilder.DropColumn(
                name: "Resolution",
                schema: "sync",
                table: "DualPaymentConflicts");

            migrationBuilder.DropColumn(
                name: "ResolutionReason",
                schema: "sync",
                table: "DualPaymentConflicts");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                schema: "sync",
                table: "DualPaymentConflicts");
        }
    }
}
