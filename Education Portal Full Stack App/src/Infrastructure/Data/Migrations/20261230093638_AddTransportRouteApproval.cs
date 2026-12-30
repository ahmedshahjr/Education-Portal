using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTransportRouteApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ApprovedAt",
                schema: "transport",
                table: "TransportRoutes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                schema: "transport",
                table: "TransportRoutes",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ChangeNumber",
                schema: "transport",
                table: "TransportRoutes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<List<string>>(
                name: "PendingChangedBy",
                schema: "transport",
                table: "TransportRoutes",
                type: "text[]",
                nullable: false,
                // Existing routes have nothing waiting for approval.
                defaultValueSql: "'{}'::text[]");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PendingSince",
                schema: "transport",
                table: "TransportRoutes",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                schema: "transport",
                table: "TransportRoutes");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                schema: "transport",
                table: "TransportRoutes");

            migrationBuilder.DropColumn(
                name: "ChangeNumber",
                schema: "transport",
                table: "TransportRoutes");

            migrationBuilder.DropColumn(
                name: "PendingChangedBy",
                schema: "transport",
                table: "TransportRoutes");

            migrationBuilder.DropColumn(
                name: "PendingSince",
                schema: "transport",
                table: "TransportRoutes");
        }
    }
}
