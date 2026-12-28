using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PublishExamTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                schema: "exams",
                table: "ExamTerms",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAt",
                schema: "exams",
                table: "ExamTerms",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublishedByAccountId",
                schema: "exams",
                table: "ExamTerms",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPublished",
                schema: "exams",
                table: "ExamTerms");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                schema: "exams",
                table: "ExamTerms");

            migrationBuilder.DropColumn(
                name: "PublishedByAccountId",
                schema: "exams",
                table: "ExamTerms");
        }
    }
}
