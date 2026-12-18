using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EducationPortal.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class OutboxMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OutboxChannels",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxChannels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxStatuses",
                schema: "lookups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "communication",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SchoolId = table.Column<int>(type: "integer", nullable: false),
                    RecipientAccountId = table.Column<string>(type: "text", nullable: false),
                    Channel = table.Column<int>(type: "integer", nullable: false),
                    Subject = table.Column<string>(type: "text", nullable: false),
                    Body = table.Column<string>(type: "text", nullable: true),
                    SourceKey = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeadLetteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                    table.UniqueConstraint("AK_OutboxMessages_PublicId", x => x.PublicId);
                    table.ForeignKey(
                        name: "FK_OutboxMessages_OutboxChannels_Channel",
                        column: x => x.Channel,
                        principalSchema: "lookups",
                        principalTable: "OutboxChannels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OutboxMessages_OutboxStatuses_Status",
                        column: x => x.Status,
                        principalSchema: "lookups",
                        principalTable: "OutboxStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OutboxMessages_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "schools",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "OutboxChannels",
                columns: new[] { "Id", "Name" },
                values: new object[] { 1, "Email" });

            migrationBuilder.InsertData(
                schema: "lookups",
                table: "OutboxStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Queued" },
                    { 2, "Retrying" },
                    { 3, "Sent" },
                    { 4, "DeadLetter" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Channel",
                schema: "communication",
                table: "OutboxMessages",
                column: "Channel");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Status",
                schema: "communication",
                table: "OutboxMessages",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_TenantId_SchoolId",
                schema: "communication",
                table: "OutboxMessages",
                columns: new[] { "TenantId", "SchoolId" });
            migrationBuilder.Sql("""
                ALTER TABLE "communication"."OutboxMessages" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "communication"."OutboxMessages" FORCE ROW LEVEL SECURITY;
                CREATE POLICY "TenantIsolation" ON "communication"."OutboxMessages"
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on')
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::integer OR coalesce(current_setting('app.tenant_bypass', true), 'off') = 'on');
                CREATE TRIGGER "TenantFromSchool" BEFORE INSERT OR UPDATE ON "communication"."OutboxMessages"
                    FOR EACH ROW EXECUTE FUNCTION public.education_portal_set_tenant();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TenantFromSchool" ON "communication"."OutboxMessages";
                DROP POLICY IF EXISTS "TenantIsolation" ON "communication"."OutboxMessages";
                ALTER TABLE "communication"."OutboxMessages" DISABLE ROW LEVEL SECURITY;
                """);
            migrationBuilder.DropTable(
                name: "OutboxMessages",
                schema: "communication");

            migrationBuilder.DropTable(
                name: "OutboxChannels",
                schema: "lookups");

            migrationBuilder.DropTable(
                name: "OutboxStatuses",
                schema: "lookups");
        }
    }
}
