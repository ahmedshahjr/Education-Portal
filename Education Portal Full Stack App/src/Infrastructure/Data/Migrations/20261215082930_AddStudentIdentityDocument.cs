using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentIdentityDocument : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdentityDocument",
                schema: "schools",
                table: "StudentProfiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityNumberEncrypted",
                schema: "schools",
                table: "StudentProfiles",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IdentityDocumentTypes",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdentityDocumentTypes", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "IdentityDocumentTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Cnic" },
                    { 2, "SaudiNationalId" },
                    { 3, "SaudiIqama" },
                    { 4, "EmiratesId" },
                    { 5, "UaeIqama" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfiles_IdentityDocument",
                schema: "schools",
                table: "StudentProfiles",
                column: "IdentityDocument");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentProfiles_IdentityDocumentTypes_IdentityDocument",
                schema: "schools",
                table: "StudentProfiles",
                column: "IdentityDocument",
                principalSchema: "lookups",
                principalTable: "IdentityDocumentTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentProfiles_IdentityDocumentTypes_IdentityDocument",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropTable(
                name: "IdentityDocumentTypes",
                schema: "lookups");

            migrationBuilder.DropIndex(
                name: "IX_StudentProfiles_IdentityDocument",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityDocument",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "IdentityNumberEncrypted",
                schema: "schools",
                table: "StudentProfiles");
        }
    }
}
