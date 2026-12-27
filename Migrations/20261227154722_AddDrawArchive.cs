using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WichtelApp.Migrations
{
    /// <inheritdoc />
    public partial class AddDrawArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DrawArchives",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<int>(type: "integer", nullable: false),
                    GroupName = table.Column<string>(type: "text", nullable: false),
                    RoundDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CapturedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ImportedFromExistingDraw = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DrawArchives", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DrawArchiveEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DrawArchiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    GiverUserId = table.Column<string>(type: "text", nullable: false),
                    ReceiverUserId = table.Column<string>(type: "text", nullable: false),
                    GiverName = table.Column<string>(type: "text", nullable: false),
                    ReceiverName = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DrawArchiveEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DrawArchiveEntries_DrawArchives_DrawArchiveId",
                        column: x => x.DrawArchiveId,
                        principalTable: "DrawArchives",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DrawArchiveEntries_DrawArchiveId",
                table: "DrawArchiveEntries",
                column: "DrawArchiveId");

            migrationBuilder.CreateIndex(
                name: "IX_DrawArchives_CapturedAtUtc",
                table: "DrawArchives",
                column: "CapturedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DrawArchives_GroupId",
                table: "DrawArchives",
                column: "GroupId");

            // Existing live draws have no recorded creation time. Mark them as imports.
            migrationBuilder.Sql("""
                INSERT INTO "DrawArchives" ("Id", "GroupId", "GroupName", "RoundDate", "CapturedAtUtc", "ImportedFromExistingDraw")
                SELECT gen_random_uuid(), g."GroupId", g."Name", g."EndDate", CURRENT_TIMESTAMP, TRUE
                FROM "Groups" g
                WHERE EXISTS (SELECT 1 FROM "DrawResults" d WHERE d."GroupId" = g."GroupId");

                INSERT INTO "DrawArchiveEntries" ("DrawArchiveId", "GiverUserId", "ReceiverUserId", "GiverName", "ReceiverName")
                SELECT a."Id", d."GiverUserId", d."ReceiverUserId",
                    COALESCE(NULLIF(BTRIM(gm."RealName"), ''), NULLIF(BTRIM(CONCAT_WS(' ', gu."FirstName", gu."LastName")), ''), gu."UserName", 'Unbekannt'),
                    COALESCE(NULLIF(BTRIM(rm."RealName"), ''), NULLIF(BTRIM(CONCAT_WS(' ', ru."FirstName", ru."LastName")), ''), ru."UserName", 'Unbekannt')
                FROM "DrawResults" d
                JOIN "DrawArchives" a ON a."GroupId" = d."GroupId"
                LEFT JOIN "AspNetUsers" gu ON gu."Id" = d."GiverUserId"
                LEFT JOIN "AspNetUsers" ru ON ru."Id" = d."ReceiverUserId"
                LEFT JOIN "GroupMembers" gm ON gm."GroupId" = d."GroupId" AND gm."UserId" = d."GiverUserId"
                LEFT JOIN "GroupMembers" rm ON rm."GroupId" = d."GroupId" AND rm."UserId" = d."ReceiverUserId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DrawArchiveEntries");

            migrationBuilder.DropTable(
                name: "DrawArchives");
        }
    }
}
