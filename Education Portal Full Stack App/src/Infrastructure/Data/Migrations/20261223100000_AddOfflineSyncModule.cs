using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds the OfflineSync module (EDP-22) to the module-code lookup table. Data only: the table shape does not change, so
    /// the model snapshot is unchanged. The module row itself comes from the module catalogue (<c>ModuleCatalog</c>).
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261223100000_AddOfflineSyncModule")]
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
