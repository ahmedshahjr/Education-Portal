using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds the catalogue modules that were added to <c>ModuleCatalog</c> after the first deployment (DataLocks, Accounting,
    /// Inventory, Clubs, OfflineSync). Development seeds them on start-up, but staging and production only get
    /// migrations, so their rows were missing and every request to them was refused with MODULE_NOT_ENABLED.
    /// Each row is inserted only when its code is not already present, so it is safe to run again. Core modules
    /// (DataLocks, Accounting) reach every school because core modules need no grant; paid modules stay off until a
    /// subscription grants them. Values match <c>ModuleCatalog</c>; the master's later changes are never overwritten.
    /// </summary>
    public partial class CatalogueModulesAdded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO modules."Modules" ("PublicId", "Code", "Name", "Description", "IsCore", "IsActive", "IsDefaultEnabled", "SortOrder", "Created", "LastModified", "IsDeleted")
                SELECT gen_random_uuid(), v.code, v.name, v.description, v.is_core, true, v.is_default, v.sort_order, now(), now(), false
                FROM (VALUES
                    (18, 'Period data locks', 'Cutoff dates that stop backdated edits, with audited temporary unlocks.', true, true, 70),
                    (19, 'Accounting', 'Chart of accounts, journal vouchers, the general ledger and financial statements.', true, true, 80),
                    (20, 'Inventory', 'Serialized school assets and staff custody.', false, false, 185),
                    (21, 'Clubs', 'Student clubs and their members.', false, false, 220),
                    (22, 'Offline sync', 'Campus-to-cloud sync of offline work and its conflict inbox.', false, false, 230)
                ) AS v(code, name, description, is_core, is_default, sort_order)
                WHERE NOT EXISTS (
                    SELECT 1 FROM modules."Modules" m WHERE m."Code" = v.code AND m."IsDeleted" = false);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data only. Modules are never deleted (the master switches them off instead), so there is nothing to undo.
        }
    }
}
