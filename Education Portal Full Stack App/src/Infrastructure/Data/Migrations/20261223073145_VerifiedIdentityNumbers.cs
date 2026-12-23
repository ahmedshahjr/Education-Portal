using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class VerifiedIdentityNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "IdentityVerifiedAt",
                schema: "schools",
                table: "UserDetails",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityVerifiedBy",
                schema: "schools",
                table: "UserDetails",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "IdentityVerifiedAt",
                schema: "schools",
                table: "StudentProfiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityVerifiedBy",
                schema: "schools",
                table: "StudentProfiles",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Details",
                schema: "audit",
                table: "SecurityAuditEvents",
                type: "character varying(4096)",
                maxLength: 4096,
                nullable: true);

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 80, "IdentityNumberVerified" },
                    { 81, "IdentityNumberOverridden" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 80);

            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "SecurityAuditEventTypes",
                keyColumn: "Id",
                keyValue: 81);

            migrationBuilder.DropColumn(
                name: "IdentityVerifiedAt",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "IdentityVerifiedBy",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "IdentityVerifiedAt",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityVerifiedBy",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "Details",
                schema: "audit",
                table: "SecurityAuditEvents");
        }
    }
}
