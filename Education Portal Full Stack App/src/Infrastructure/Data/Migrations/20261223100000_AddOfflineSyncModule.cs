using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds the OfflineSync module (EDP-22) to the module-code lookup table. Data only: the table shape does not change, so
    /// the model snapshot is unchanged (the Designer file is the previous model, as <c>dotnet ef</c> writes it). The module row
    /// itself comes from the module catalogue (<c>ModuleCatalog</c>).
    /// </summary>
    /// <inheritdoc />
    public partial class AddOfflineSyncModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "lookups",
                table: "ModuleCodes",
                columns: new[] { "Id", "Name" },
                values: new object[] { 22, "OfflineSync" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "lookups",
                table: "ModuleCodes",
                keyColumn: "Id",
                keyValue: 22);
        }
    }
}
