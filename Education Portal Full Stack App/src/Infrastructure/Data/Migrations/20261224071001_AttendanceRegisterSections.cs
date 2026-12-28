using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceRegisterSections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceRegisters_SchoolId_CourseId_Date",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.AlterColumn<int>(
                name: "CourseId",
                schema: "attendance",
                table: "AttendanceRegisters",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "SectionId",
                schema: "attendance",
                table: "AttendanceRegisters",
                type: "integer",
                nullable: true);

            // Registers saved before sections are matched to the section of their course's class on the same campus, when there is one
            // (the first such section). A register with no matching section keeps no section and is not shown in section views.
            migrationBuilder.Sql(
                """
                UPDATE attendance."AttendanceRegisters" AS r
                SET "SectionId" = s."Id"
                FROM academics."Courses" AS c
                INNER JOIN academics."Sections" AS s
                    ON s."ClassOfferingId" = c."ClassOfferingId" AND s."CampusId" = c."CampusId"
                WHERE r."CourseId" = c."Id"
                  AND r."SectionId" IS NULL
                  AND s."Id" = (
                      SELECT MIN(x."Id") FROM academics."Sections" AS x
                      WHERE x."ClassOfferingId" = c."ClassOfferingId" AND x."CampusId" = c."CampusId");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_SchoolId_CourseId_Date",
                schema: "attendance",
                table: "AttendanceRegisters",
                columns: new[] { "SchoolId", "CourseId", "Date" },
                unique: true,
                filter: "\"CourseId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_SchoolId_SectionId_Date",
                schema: "attendance",
                table: "AttendanceRegisters",
                columns: new[] { "SchoolId", "SectionId", "Date" },
                unique: true,
                filter: "\"SectionId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_SectionId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "SectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRegisters_Sections_SectionId",
                schema: "attendance",
                table: "AttendanceRegisters",
                column: "SectionId",
                principalSchema: "academics",
                principalTable: "Sections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRegisters_Sections_SectionId",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRegisters_SchoolId_CourseId_Date",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRegisters_SchoolId_SectionId_Date",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRegisters_SectionId",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.DropColumn(
                name: "SectionId",
                schema: "attendance",
                table: "AttendanceRegisters");

            migrationBuilder.AlterColumn<int>(
                name: "CourseId",
                schema: "attendance",
                table: "AttendanceRegisters",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisters_SchoolId_CourseId_Date",
                schema: "attendance",
                table: "AttendanceRegisters",
                columns: new[] { "SchoolId", "CourseId", "Date" },
                unique: true);
        }
    }
}
