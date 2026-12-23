using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUnmaskRight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RolePermissions_NeedView",
                schema: "access",
                table: "RolePermissions");

            migrationBuilder.AddColumn<string>(
                name: "IdentityNumberMasked",
                schema: "schools",
                table: "UserDetails",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityNumberMasked",
                schema: "schools",
                table: "StudentProfiles",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanUnmask",
                schema: "access",
                table: "RolePermissions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RolePermissions_NeedView",
                schema: "access",
                table: "RolePermissions",
                sql: "\"CanView\" OR NOT (\"CanCreate\" OR \"CanEdit\" OR \"CanDelete\" OR \"CanApprove\" OR \"CanExport\" OR \"CanViewHistory\" OR \"CanUnmask\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RolePermissions_NeedView",
                schema: "access",
                table: "RolePermissions");

            migrationBuilder.DropColumn(
                name: "IdentityNumberMasked",
                schema: "schools",
                table: "UserDetails");

            migrationBuilder.DropColumn(
                name: "IdentityNumberMasked",
                schema: "schools",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "CanUnmask",
                schema: "access",
                table: "RolePermissions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RolePermissions_NeedView",
                schema: "access",
                table: "RolePermissions",
                sql: "\"CanView\" OR NOT (\"CanCreate\" OR \"CanEdit\" OR \"CanDelete\" OR \"CanApprove\" OR \"CanExport\" OR \"CanViewHistory\")");
        }
    }
}
