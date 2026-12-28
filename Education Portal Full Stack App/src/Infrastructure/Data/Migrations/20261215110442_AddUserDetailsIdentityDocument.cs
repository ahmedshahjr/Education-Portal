using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserDetailsIdentityDocument : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdentityDocument",
                schema: "schools",
                table: "UserDetails",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityNumberEncrypted",
                schema: "schools",
                table: "UserDetails",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDetails_IdentityDocument",
                schema: "schools",
                table: "UserDetails",
                column: "IdentityDocument");

            migrationBuilder.AddForeignKey(
                name: "FK_UserDetails_IdentityDocumentTypes_IdentityDocument",
                schema: "schools",
                table: "UserDetails",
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
                name: "FK_UserDetails_IdentityDocumentTypes_IdentityDocument",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropIndex(
                name: "IX_UserDetails_IdentityDocument",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "IdentityDocument",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "IdentityNumberEncrypted",
                schema: "schools",
                table: "UserDetails");
        }
    }
}
