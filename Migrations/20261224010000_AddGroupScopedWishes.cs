using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WichtelApp.Migrations
{
    public partial class AddGroupScopedWishes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GroupId",
                table: "Wishes",
                type: "integer",
                nullable: true);

            // Preserve existing wishes for every group the owner belongs to.
            migrationBuilder.Sql("""
                INSERT INTO "Wishes" ("Title", "Link", "Price", "UserId", "GroupId")
                SELECT DISTINCT w."Title", w."Link", w."Price", w."UserId", gm."GroupId"
                FROM "Wishes" AS w
                INNER JOIN "GroupMembers" AS gm ON gm."UserId" = w."UserId"
                WHERE w."GroupId" IS NULL;

                DELETE FROM "Wishes" AS w
                WHERE w."GroupId" IS NULL
                  AND EXISTS (
                      SELECT 1 FROM "GroupMembers" AS gm WHERE gm."UserId" = w."UserId"
                  );
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Wishes_GroupId",
                table: "Wishes",
                column: "GroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_Wishes_Groups_GroupId",
                table: "Wishes",
                column: "GroupId",
                principalTable: "Groups",
                principalColumn: "GroupId",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Wishes_Groups_GroupId",
                table: "Wishes");

            migrationBuilder.DropIndex(
                name: "IX_Wishes_GroupId",
                table: "Wishes");

            migrationBuilder.DropColumn(
                name: "GroupId",
                table: "Wishes");
        }
    }
}
